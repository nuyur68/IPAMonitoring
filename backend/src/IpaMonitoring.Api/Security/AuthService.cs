using System.DirectoryServices.Protocols;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace IpaMonitoring.Api.Security;

public sealed class AuthService(
    IDistributedCache cache,
    IOptions<AuthenticationSettings> settingsAccessor,
    ILogger<AuthService> logger) : IAuthService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string SessionCachePrefix = "auth:session:";
    private static readonly TimeSpan MinimumSessionTtl = TimeSpan.FromMinutes(15);

    public async Task<AuthSession?> LoginAsync(
        string login,
        string password,
        string? domain,
        string? remoteIp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var normalizedLogin = login.Trim();
        var normalizedPassword = password.Trim();
        var settings = settingsAccessor.Value;

        AuthUserInfo? user = await TryAuthenticateLdapAsync(
            normalizedLogin,
            normalizedPassword,
            string.IsNullOrWhiteSpace(domain) ? null : domain.Trim(),
            settings,
            cancellationToken);

        user ??= TryAuthenticateLocalAdmin(normalizedLogin, normalizedPassword, settings.LocalAdmin);

        if (user is null)
        {
            logger.LogWarning("Authentication failed for login '{Login}' from '{RemoteIp}'", normalizedLogin, remoteIp ?? "n/a");
            return null;
        }

        var ttl = TimeSpan.FromMinutes(Math.Max(settings.Session.TokenTtlMinutes, (int)MinimumSessionTtl.TotalMinutes));
        var session = new AuthSession(
            Token: GenerateToken(),
            Login: user.Login,
            FullName: user.FullName,
            Email: user.Email,
            Role: user.Role,
            AuthSource: user.AuthSource,
            ExpiresAtUtc: DateTimeOffset.UtcNow.Add(ttl));

        await cache.SetStringAsync(
            SessionCachePrefix + session.Token,
            JsonSerializer.Serialize(session, JsonOptions),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpiration = session.ExpiresAtUtc
            },
            cancellationToken);

        return session;
    }

    public async Task<AuthSession?> GetSessionAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var json = await cache.GetStringAsync(SessionCachePrefix + token.Trim(), cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var session = JsonSerializer.Deserialize<AuthSession>(json, JsonOptions);
        if (session is null || session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            await LogoutAsync(token, cancellationToken);
            return null;
        }

        return session;
    }

    public Task LogoutAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.CompletedTask;
        }

        return cache.RemoveAsync(SessionCachePrefix + token.Trim(), cancellationToken);
    }

    private async Task<AuthUserInfo?> TryAuthenticateLdapAsync(
        string login,
        string password,
        string? domain,
        AuthenticationSettings settings,
        CancellationToken cancellationToken)
    {
        var ldap = settings.Ldap;
        if (!ldap.Enabled || string.IsNullOrWhiteSpace(ldap.Host))
        {
            return null;
        }

        try
        {
            var identifier = new LdapDirectoryIdentifier(ldap.Host, ldap.Port);
            using var connection = new LdapConnection(identifier)
            {
                AuthType = AuthType.Basic,
                Timeout = TimeSpan.FromSeconds(Math.Clamp(ldap.TimeoutSeconds, 3, 30))
            };

            connection.SessionOptions.ProtocolVersion = 3;
            connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
            connection.SessionOptions.SecureSocketLayer = ldap.UseSsl;

            var bindLogin = BuildBindLogin(login, domain, ldap.Domain);
            connection.Bind(new NetworkCredential(bindLogin, password));

            cancellationToken.ThrowIfCancellationRequested();

            var fullName = login;
            var email = string.Empty;
            var role = "Operator";

            if (!string.IsNullOrWhiteSpace(ldap.BaseDn))
            {
                var userFilter = string.Format(
                    ldap.UserFilter,
                    EscapeLdapFilterValue(login));

                var searchRequest = new SearchRequest(
                    ldap.BaseDn,
                    userFilter,
                    SearchScope.Subtree,
                    ["displayName", "mail", "memberOf", "sAMAccountName"]);

                var response = (SearchResponse)connection.SendRequest(searchRequest);
                var entry = response.Entries.Cast<SearchResultEntry>().FirstOrDefault();

                if (entry is not null)
                {
                    fullName = ReadAttribute(entry, "displayName") ?? fullName;
                    email = ReadAttribute(entry, "mail") ?? email;

                    if (!string.IsNullOrWhiteSpace(ldap.AdminGroupDn))
                    {
                        var memberOfValues = ReadAttributes(entry, "memberOf");
                        if (memberOfValues.Any(value =>
                                value.Contains(ldap.AdminGroupDn, StringComparison.OrdinalIgnoreCase)))
                        {
                            role = "Administrator";
                        }
                    }
                }
            }

            return new AuthUserInfo(
                Login: login,
                FullName: fullName,
                Email: email,
                Role: role,
                AuthSource: "ldap");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "LDAP authentication failed for login '{Login}'", login);
            return null;
        }
    }

    private static AuthUserInfo? TryAuthenticateLocalAdmin(string login, string password, LocalAdminSettings settings)
    {
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.Login))
        {
            return null;
        }

        if (!string.Equals(login, settings.Login.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!VerifyLocalAdminPassword(password, settings))
        {
            return null;
        }

        return new AuthUserInfo(
            Login: settings.Login.Trim(),
            FullName: string.IsNullOrWhiteSpace(settings.FullName) ? settings.Login.Trim() : settings.FullName.Trim(),
            Email: settings.Email.Trim(),
            Role: string.IsNullOrWhiteSpace(settings.Role) ? "Administrator" : settings.Role.Trim(),
            AuthSource: "local");
    }

    private static bool VerifyLocalAdminPassword(string password, LocalAdminSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.PasswordHash))
        {
            return VerifyPbkdf2(password, settings.PasswordHash);
        }

        if (string.IsNullOrWhiteSpace(settings.Password))
        {
            return false;
        }

        return FixedTimeEquals(password, settings.Password);
    }

    private static bool VerifyPbkdf2(string password, string serializedHash)
    {
        var parts = serializedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4 || !string.Equals(parts[0], "pbkdf2", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!int.TryParse(parts[1], out var iterations) || iterations < 10_000)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;

        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static string GenerateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string BuildBindLogin(string login, string? explicitDomain, string configuredDomain)
    {
        if (login.Contains('@') || login.Contains('\\'))
        {
            return login;
        }

        var domain = !string.IsNullOrWhiteSpace(explicitDomain) ? explicitDomain : configuredDomain;
        if (string.IsNullOrWhiteSpace(domain))
        {
            return login;
        }

        return $"{domain}\\{login}";
    }

    private static string EscapeLdapFilterValue(string value)
    {
        return value
            .Replace("\\", "\\5c", StringComparison.Ordinal)
            .Replace("*", "\\2a", StringComparison.Ordinal)
            .Replace("(", "\\28", StringComparison.Ordinal)
            .Replace(")", "\\29", StringComparison.Ordinal)
            .Replace("\0", "\\00", StringComparison.Ordinal);
    }

    private static string? ReadAttribute(SearchResultEntry entry, string name)
    {
        if (!entry.Attributes.Contains(name))
        {
            return null;
        }

        var values = entry.Attributes[name]?.GetValues(typeof(string));
        return values is { Length: > 0 } ? values[0] as string : null;
    }

    private static IReadOnlyCollection<string> ReadAttributes(SearchResultEntry entry, string name)
    {
        if (!entry.Attributes.Contains(name))
        {
            return [];
        }

        var values = entry.Attributes[name]?.GetValues(typeof(string));
        if (values is null || values.Length == 0)
        {
            return [];
        }

        return values.Cast<string>().ToArray();
    }
}

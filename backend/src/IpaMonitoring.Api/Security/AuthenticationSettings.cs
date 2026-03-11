namespace IpaMonitoring.Api.Security;

public sealed class AuthenticationSettings
{
    public const string SectionName = "Authentication";

    public LdapSettings Ldap { get; init; } = new();

    public LocalAdminSettings LocalAdmin { get; init; } = new();

    public SessionSettings Session { get; init; } = new();
}

public sealed class LdapSettings
{
    public bool Enabled { get; init; }

    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 389;

    public bool UseSsl { get; init; }

    public string Domain { get; init; } = string.Empty;

    public string BaseDn { get; init; } = string.Empty;

    public string UserFilter { get; init; } = "(sAMAccountName={0})";

    public string AdminGroupDn { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 8;
}

public sealed class LocalAdminSettings
{
    public bool Enabled { get; init; } = true;

    public string Login { get; init; } = "admin";

    public string Password { get; init; } = "Admin123!";

    public string PasswordHash { get; init; } = string.Empty;

    public string FullName { get; init; } = "Тестовый администратор";

    public string Email { get; init; } = "admin@ipamonitoring.local";

    public string Role { get; init; } = "Administrator";
}

public sealed class SessionSettings
{
    public int TokenTtlMinutes { get; init; } = 480;
}

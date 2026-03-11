namespace IpaMonitoring.Api.Security;

public interface IAuthService
{
    Task<AuthSession?> LoginAsync(string login, string password, string? domain, string? remoteIp, CancellationToken cancellationToken = default);

    Task<AuthSession?> GetSessionAsync(string token, CancellationToken cancellationToken = default);

    Task LogoutAsync(string token, CancellationToken cancellationToken = default);
}

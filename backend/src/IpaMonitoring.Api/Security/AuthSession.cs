namespace IpaMonitoring.Api.Security;

public sealed record AuthSession(
    string Token,
    string Login,
    string FullName,
    string Email,
    string Role,
    string AuthSource,
    DateTimeOffset ExpiresAtUtc);

public sealed record AuthUserInfo(
    string Login,
    string FullName,
    string Email,
    string Role,
    string AuthSource);

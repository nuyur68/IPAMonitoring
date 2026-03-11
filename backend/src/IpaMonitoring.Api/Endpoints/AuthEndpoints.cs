using System.Security.Claims;
using IpaMonitoring.Api.Security;

namespace IpaMonitoring.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/login", async (
                LoginRequest request,
                HttpContext httpContext,
                IAuthService authService,
                CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return Results.BadRequest(new LoginErrorResponse("Укажите логин и пароль."));
                }

                var session = await authService.LoginAsync(
                    request.Login,
                    request.Password,
                    request.Domain,
                    httpContext.Connection.RemoteIpAddress?.ToString(),
                    cancellationToken);

                if (session is null)
                {
                    return Results.Unauthorized();
                }

                return Results.Ok(new LoginResponse(
                    session.Token,
                    session.ExpiresAtUtc,
                    new AuthUserResponse(
                        session.Login,
                        session.FullName,
                        session.Email,
                        session.Role,
                        session.AuthSource)));
            })
            .AllowAnonymous()
            .RequireRateLimiting("auth-login");

        group.MapPost("/logout", async (
                HttpContext httpContext,
                IAuthService authService,
                CancellationToken cancellationToken) =>
            {
                var token = ExtractBearerToken(httpContext);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    await authService.LogoutAsync(token, cancellationToken);
                }

                return Results.Ok();
            })
            .RequireAuthorization();

        group.MapGet("/me", (HttpContext httpContext) =>
            {
                var user = httpContext.User;

                var response = new AuthUserResponse(
                    Login: user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                    FullName: user.FindFirstValue("full_name") ?? user.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
                    Email: user.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                    Role: user.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                    AuthSource: user.FindFirstValue("auth_source") ?? "unknown");

                return Results.Ok(response);
            })
            .RequireAuthorization();

        return group;
    }

    private static string? ExtractBearerToken(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return header["Bearer ".Length..].Trim();
    }

    private sealed record LoginRequest(string Login, string Password, string? Domain);

    private sealed record AuthUserResponse(
        string Login,
        string FullName,
        string Email,
        string Role,
        string AuthSource);

    private sealed record LoginResponse(
        string AccessToken,
        DateTimeOffset ExpiresAtUtc,
        AuthUserResponse User);

    private sealed record LoginErrorResponse(string Message);
}

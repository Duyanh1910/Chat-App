using System.Security.Claims;
using ChatApp.Application.Authentication.Commands.Login;
using ChatApp.WebApi.Authentication;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ChatApp.WebApi.Endpoints.Authentication.Login;

public sealed class LoginEndpoint(IOptions<ChatAuthenticationOptions> options)
    : Endpoint<LoginRequest, LoginResponse>
{
    public override void Configure()
    {
        Post("login");
        Group<AuthenticationGroup>();
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting("auth-login"));
        Summary(summary =>
        {
            summary.Summary = "Log in";
            summary.Description = "Validates credentials and creates a revocable HttpOnly cookie session containing system role claims.";
            summary.Response<LoginResponse>(StatusCodes.Status200OK, "Login succeeded.");
            summary.Response(StatusCodes.Status401Unauthorized, "Email or password is incorrect.");
            summary.Response(StatusCodes.Status429TooManyRequests, "Too many login attempts.");
        });
    }

    public override async Task HandleAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var expiresAt = request.RememberMe
            ? DateTimeOffset.UtcNow.AddDays(settings.PersistentSessionLifetimeDays)
            : DateTimeOffset.UtcNow.AddHours(settings.SessionLifetimeHours);

        var result = await new LoginCommand(request.Email, request.Password, expiresAt)
            .ExecuteAsync(cancellationToken);

        if (result is null)
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, result.UserId.ToString()),
            new Claim(ClaimTypes.Name, result.Username),
            new Claim(ClaimTypes.Email, result.Email),
            new Claim(ChatClaimTypes.SessionId, result.SessionId.ToString())
        };
        claims.AddRange(result.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = request.RememberMe,
                ExpiresUtc = result.ExpiresAt
            });

        await Send.OkAsync(
            new LoginResponse(
                result.UserId,
                result.Username,
                result.Email,
                result.Roles,
                result.ExpiresAt),
            cancellationToken);
    }
}

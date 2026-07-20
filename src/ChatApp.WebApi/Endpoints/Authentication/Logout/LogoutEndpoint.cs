using ChatApp.Application.Authentication.Commands.Logout;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Realtime;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Endpoints.Authentication.Logout;

public sealed class LogoutEndpoint(IChatConnectionRegistry connectionRegistry)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("logout");
        Group<AuthenticationGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Log out";
            summary.Description = "Revokes the current server-side session and removes the authentication cookie.";
            summary.Response(StatusCodes.Status204NoContent, "Logout succeeded.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
        });
    }

    public override async Task HandleAsync(CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetSessionId(out var sessionId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        await new LogoutCommand(sessionId).ExecuteAsync(cancellationToken);
        connectionRegistry.AbortSession(sessionId);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await Send.NoContentAsync(cancellationToken);
    }
}

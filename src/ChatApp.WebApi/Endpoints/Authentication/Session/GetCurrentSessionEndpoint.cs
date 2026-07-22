using ChatApp.Application.Authentication.Queries.GetCurrentSession;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Authentication.Login;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Authentication.Session;

public sealed class GetCurrentSessionEndpoint : EndpointWithoutRequest<LoginResponse>
{
    public override void Configure()
    {
        Get("session");
        Group<AuthenticationGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get the current session";
            summary.Description = "Returns the authenticated user, system roles, and active session expiry.";
            summary.Response<LoginResponse>(StatusCodes.Status200OK, "Session returned.");
            summary.Response(StatusCodes.Status401Unauthorized, "Session is not active.");
        });
    }

    public override async Task HandleAsync(CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId) ||
            !HttpContext.User.TryGetSessionId(out var sessionId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetCurrentSessionQuery(sessionId, userId)
            .ExecuteAsync(cancellationToken);
        if (result is null)
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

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

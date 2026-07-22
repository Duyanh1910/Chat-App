using ChatApp.Application.AuditLog.Queries;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

public sealed class ListAuditLogEndpoint : Endpoint<ListAuditLogRequest, GetAuditLogsResult>
{
    public override void Configure()
    {
        Get("/");
        Group<AuditLogsGroup>();
        Summary(summary =>
        {
            summary.Summary = "List audit logs";
            summary.Description = "Administrators can filter audit events by actor, event, entity, action, trace, and creation time.";
            summary.Response<GetAuditLogsResult>(StatusCodes.Status200OK, "Audit logs returned.");
            summary.Response(StatusCodes.Status400BadRequest, "The filters are invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The Admin role is required.");
        });
    }

    public override async Task HandleAsync(
        ListAuditLogRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var requestingUserId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetAuditLogQuery(
                requestingUserId,
                request.UserId,
                request.Username,
                request.EventType,
                request.AuditableType,
                request.AuditableId,
                request.Action,
                request.TraceId,
                request.From,
                request.To,
                request.Limit,
                request.Offset)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(result, cancellationToken);
    }
}

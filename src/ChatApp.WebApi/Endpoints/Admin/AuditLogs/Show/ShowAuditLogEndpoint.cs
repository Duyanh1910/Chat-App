using ChatApp.Application.AuditLogs.Queries;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Show;

public sealed class ShowAuditLogEndpoint
    : Endpoint<ShowAuditLogRequest, AuditLogResponse>
{
    public override void Configure()
    {
        Get("{auditLogId:guid}");
        Group<AuditLogsGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get an audit log by id";
            summary.Description = "Returns full audit details including the user who performed the action.";
            summary.Response<AuditLogResponse>(StatusCodes.Status200OK, "Audit log returned.");
            summary.Response(StatusCodes.Status400BadRequest, "The audit log id is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The Admin role is required.");
            summary.Response(StatusCodes.Status404NotFound, "Audit log not found.");
        });
    }

    public override async Task HandleAsync(
        ShowAuditLogRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var requestingUserId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetAuditLogByIdQuery(requestingUserId, request.AuditLogId)
            .ExecuteAsync(cancellationToken);
        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(AuditLogResponse.FromResult(result), cancellationToken);
    }
}

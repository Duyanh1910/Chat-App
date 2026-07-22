using ChatApp.Application.AuditLog.Queries;
using FastEndpoints;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

public sealed class GetAuditLogByIdEndpoint
    : Endpoint<GetAuditLogByIdRequest, GetAuditLogResult>
{
    public override void Configure()
    {
        Get("{auditLogId:guid}");
        Group<AuditLogsGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get an audit log by id";
            summary.Description = "Returns full audit details including the user who performed the action.";
            summary.Response<GetAuditLogResult>(StatusCodes.Status200OK, "Audit log returned.");
            summary.Response(StatusCodes.Status400BadRequest, "The audit log id is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The Admin role is required.");
            summary.Response(StatusCodes.Status404NotFound, "Audit log not found.");
        });
    }

    public override async Task HandleAsync(
        GetAuditLogByIdRequest request,
        CancellationToken cancellationToken)
    {
        var result = await new GetAuditLogByIdQuery(request.AuditLogId)
            .ExecuteAsync(cancellationToken);
        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(result, cancellationToken);
    }
}

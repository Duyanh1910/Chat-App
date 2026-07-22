using ChatApp.Application.AuditLogs.Queries;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Index;

public sealed class IndexAuditLogsEndpoint
    : Endpoint<IndexAuditLogsRequest, PaginatedResponse<AuditLogResponse>>
{
    public override void Configure()
    {
        Get("/");
        Group<AuditLogsGroup>();
        Summary(summary =>
        {
            summary.Summary = "List audit logs";
            summary.Description = "Administrators can filter audit events by actor, event, entity, action, trace, and creation time.";
            summary.Response<PaginatedResponse<AuditLogResponse>>(
                StatusCodes.Status200OK,
                "Audit logs returned.");
            summary.Response(StatusCodes.Status400BadRequest, "The filters are invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The Admin role is required.");
        });
    }

    public override async Task HandleAsync(
        IndexAuditLogsRequest request,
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
                request.Page,
                request.PerPage)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new PaginatedResponse<AuditLogResponse>(
                result.Items.Select(AuditLogResponse.FromResult).ToArray(),
                result.Page,
                result.PerPage,
                result.Total,
                result.HasNext),
            cancellationToken);
    }
}

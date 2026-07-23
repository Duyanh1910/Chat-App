using ChatApp.Application.Database.Queries.GetDatabaseTables;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.Database.DatabaseTables;

public sealed class IndexDatabaseTablesEndpoint
    : EndpointWithoutRequest<GetDatabaseTablesResult>
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var result = await new GetDatabaseTablesQuery(userId)
            .ExecuteAsync(ct);
        await Send.OkAsync(result, ct);
    }

    public override void Configure()
    {
        Get("/tables");
        Group<DatabaseGroup>();
        Summary(summary =>
        {
            summary.Summary = "List database tables";
            summary.Description = "Administrators can see all database tables";
            summary.Response<GetDatabaseTablesResult>(
                StatusCodes.Status200OK,
                "Tables returned.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The Admin role is required.");
        });
    }
}

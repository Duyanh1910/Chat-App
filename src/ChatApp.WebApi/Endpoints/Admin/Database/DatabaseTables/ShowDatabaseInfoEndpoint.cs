using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.Database.DatabaseTables;

public sealed class ShowDatabaseInfoEndpoint
    : EndpointWithoutRequest<GetDatabaseInfoResult>
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var result = await new GetDatabaseInfoQuery(userId)
            .ExecuteAsync(ct);

        await Send.OkAsync(result, ct);
    }

    public override void Configure()
    {
        Get("/");
        Group<DatabaseGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get database info";
            summary.Description = "Administrators can see database info";
            summary.Response<GetDatabaseInfoResult>(
                StatusCodes.Status200OK,
                "Info returned.");
            summary.Response(
                StatusCodes.Status401Unauthorized,
                "Authentication is required.");
            summary.Response(
                StatusCodes.Status403Forbidden,
                "The Admin role is required.");
        });
    }
}

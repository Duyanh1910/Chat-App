using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.Database.Export;

public sealed class ExportDatabaseEndpoint : Endpoint<ExportDatabaseRequest>
{
    public override void Configure()
    {
        Post("/export");
        Group<DatabaseGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Export the PostgreSQL database";
            summary.Description =
                "Downloads a PostgreSQL custom-format archive. Tables marked " +
                "to exclude data retain their schema but omit their rows.";
            summary.Response(
                StatusCodes.Status200OK,
                "Database archive returned.");
            summary.Response(
                StatusCodes.Status400BadRequest,
                "The export selection is invalid.");
            summary.Response(
                StatusCodes.Status401Unauthorized,
                "Authentication is required.");
            summary.Response(
                StatusCodes.Status403Forbidden,
                "The Admin role is required.");
            summary.Response(
                StatusCodes.Status500InternalServerError,
                "The database export failed.");
        });
    }

    public override async Task HandleAsync(
        ExportDatabaseRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new ExportDatabaseCommand(
                userId,
                request.ExportEntireDatabase,
                request.OutputFileName,
                request.Tables,
                request.ExcludeDataTables)
            .ExecuteAsync(cancellationToken);

        await using var content = result.Content;
        await Send.StreamAsync(
            content,
            result.FileName,
            result.FileSize,
            "application/octet-stream",
            enableRangeProcessing: false,
            cancellation: cancellationToken);
    }
}

using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.Application.Database.Commands.ImportDatabase;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Admin.Database.Export;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.Database.Import;

public sealed class ImportDatabaseEndpoint : Endpoint<ImportDatabaseRequest>
{
    public override void Configure()
    {
        Post("/import");
        Group<DatabaseGroup>();
        EnableAntiforgery();
        AllowFileUploads();
        Summary(summary =>
        {
            summary.Summary = "Import the PostgreSQL database";
            summary.Description =
                "Import the PostgreSQL database";
            summary.Response(
                StatusCodes.Status200OK,
                "Database imported.");
            summary.Response(
                StatusCodes.Status400BadRequest,
                "The import selection is invalid.");
            summary.Response(
                StatusCodes.Status401Unauthorized,
                "Authentication is required.");
            summary.Response(
                StatusCodes.Status403Forbidden,
                "The Admin role is required.");
            summary.Response(
                StatusCodes.Status500InternalServerError,
                "The database import failed.");
        });
    }

    public override async Task HandleAsync(
        ImportDatabaseRequest request,
        CancellationToken ct)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var result = await new ImportDatabaseCommand(
            userId,
            request.File.OpenReadStream(),
            request.File.FileName,
            request.WipeBeforeImport,
            request.IgnoreError,
            request.RunMigrationAfterImport).ExecuteAsync(ct);

        await Send.OkAsync(result, ct);
    }
}

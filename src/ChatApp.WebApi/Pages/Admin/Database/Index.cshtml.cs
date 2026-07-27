using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.Application.Database.Commands.ImportDatabase;
using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.Application.Database.Queries.GetDatabaseTables;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Admin.Database.Import;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChatApp.WebApi.Pages.Admin.Database;

[Authorize(Roles = Role.AdminName)]
public sealed class IndexModel(
    GetDatabaseInfoQueryHandler databaseInfoHandler,
    GetDatabaseTablesQueryHandler databaseTablesHandler,
    ExportDatabaseCommandHandler exportDatabaseHandler,
    ImportDatabaseCommandHandler importDatabaseHandler)
    : PageModel
{
    [BindProperty]
    public bool ExportEntireDatabase { get; set; }

    [BindProperty]
    public string? OutputFileName { get; set; }

    [BindProperty]
    public List<string> SelectedTables { get; set; } = [];

    [BindProperty]
    public List<string> ExcludeDataTables { get; set; } = [];

    [BindProperty]
    public IFormFile? ImportFile { get; set; }

    [BindProperty]
    public bool WipeBeforeImport { get; set; }

    [BindProperty]
    public bool IgnoreImportErrors { get; set; }

    [BindProperty]
    public bool RunMigrationAfterImport { get; set; }

    public string ActiveTab { get; private set; } = "export";

    public GetDatabaseInfoResult? DatabaseInfo { get; private set; }

    public ImportDatabaseResult? ImportResult { get; private set; }

    public string? ImportError { get; private set; }

    public string? ImportDiagnostic { get; private set; }

    public IReadOnlyCollection<DatabaseTableItemResult> Tables
    {
        get;
        private set;
    } = [];

    public async Task<IActionResult> OnGetAsync(
        string? tab,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        ActiveTab = string.Equals(
            tab,
            "import",
            StringComparison.OrdinalIgnoreCase)
            ? "import"
            : "export";
        await LoadDatabaseAsync(userId, cancellationToken);
        OutputFileName =
            $"{DatabaseInfo?.DatabaseName ?? "chatapp"}_" +
            $"{DateTimeOffset.UtcNow:yyyy-MM-dd_HH-mm-ss}.dump";

        return Page();
    }

    public async Task<IActionResult> OnPostExportAsync(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await LoadDatabaseAsync(userId, cancellationToken);

        SelectedTables = ExportDatabaseCommandHandler
            .SanitizeTableNames(SelectedTables)
            .ToList();
        ExcludeDataTables = ExportDatabaseCommandHandler
            .SanitizeTableNames(ExcludeDataTables)
            .ToList();

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var result = await exportDatabaseHandler.ExecuteAsync(
                new ExportDatabaseCommand(
                    userId,
                    ExportEntireDatabase,
                    OutputFileName,
                    SelectedTables,
                    ExcludeDataTables),
                cancellationToken);

            return File(
                result.Content,
                "application/octet-stream",
                result.FileName);
        }
        catch (InvalidRequestException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return Page();
        }
        catch (DatabaseExportException)
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            ModelState.AddModelError(
                string.Empty,
                "Không thể xuất database. Hãy kiểm tra pg_dump và thử lại.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostImportAsync(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        ActiveTab = "import";
        await LoadDatabaseAsync(userId, cancellationToken);

        if (ImportFile is null)
        {
            ModelState.AddModelError(
                nameof(ImportFile),
                "Vui lòng chọn file .dump.");
            return Page();
        }

        var request = new ImportDatabaseRequest
        {
            File = ImportFile,
            WipeBeforeImport = WipeBeforeImport,
            IgnoreError = IgnoreImportErrors,
            RunMigrationAfterImport = RunMigrationAfterImport
        };
        var validation = await new ImportDatabaseRequestValidator()
            .ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(nameof(ImportFile), error.ErrorMessage);
            }

            return Page();
        }

        try
        {
            await using var content = ImportFile.OpenReadStream();
            ImportResult = await importDatabaseHandler.ExecuteAsync(
                new ImportDatabaseCommand(
                    userId,
                    content,
                    ImportFile.FileName,
                    WipeBeforeImport,
                    IgnoreImportErrors,
                    RunMigrationAfterImport),
                cancellationToken);
            return Page();
        }
        catch (DatabaseImportException exception)
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            ImportError = exception.Message;
            ImportDiagnostic = exception.DiagnosticDetails;
            return Page();
        }
    }

    private async Task LoadDatabaseAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        DatabaseInfo = await databaseInfoHandler.ExecuteAsync(
            new GetDatabaseInfoQuery(userId),
            cancellationToken);
        var result = await databaseTablesHandler.ExecuteAsync(
            new GetDatabaseTablesQuery(userId),
            cancellationToken);
        Tables = result.Tables;
    }
}

using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.Application.Database.Queries.GetDatabaseTables;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChatApp.WebApi.Pages.Admin.Database;

[Authorize(Roles = Role.AdminName)]
public sealed class IndexModel(
    GetDatabaseInfoQueryHandler databaseInfoHandler,
    GetDatabaseTablesQueryHandler databaseTablesHandler,
    ExportDatabaseCommandHandler exportDatabaseHandler)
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

    public GetDatabaseInfoResult? DatabaseInfo { get; private set; }

    public IReadOnlyCollection<DatabaseTableItemResult> Tables
    {
        get;
        private set;
    } = [];

    public async Task<IActionResult> OnGetAsync(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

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

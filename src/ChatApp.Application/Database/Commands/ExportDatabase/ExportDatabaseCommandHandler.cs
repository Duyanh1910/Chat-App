using System.Text;
using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;

namespace ChatApp.Application.Database.Commands.ExportDatabase;

public sealed class ExportDatabaseCommandHandler(
    IDatabaseExporter databaseExporter,
    IDatabaseTableReader tableReader,
    IUserRoleService userRoleService)
    : ICommandHandler<ExportDatabaseCommand, ExportDatabaseResult>
{
    private const int MaxFileNameStemLength = 100;

    public async Task<ExportDatabaseResult> ExecuteAsync(
        ExportDatabaseCommand command,
        CancellationToken ct)
    {
        var isAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            ct);

        if (!isAdmin)
        {
            throw new ForbiddenOperationException(
                "Only system administrators can export the database.");
        }

        var tables = SanitizeTableNames(command.Tables);
        var excludeDataTables = SanitizeTableNames(
            command.ExcludeDataTables);

        if (command.ExportEntireDatabase)
        {
            if (tables.Count > 0)
            {
                throw new InvalidRequestException(
                    "Tables must not be supplied when exporting the entire database.");
            }
        }
        else
        {
            if (tables.Count == 0)
            {
                throw new InvalidRequestException(
                    "At least one table must be selected.");
            }

            var excludedTableOutsideSelection = excludeDataTables
                .Where(table => !tables.Contains(
                    table,
                    StringComparer.Ordinal))
                .ToArray();

            if (excludedTableOutsideSelection.Length > 0)
            {
                throw new InvalidRequestException(
                    "Excluded-data tables must also be selected for export: " +
                    $"{string.Join(", ", excludedTableOutsideSelection)}.");
            }
        }

        await ValidateTableNamesAsync(
            tables.Concat(excludeDataTables).Distinct(StringComparer.Ordinal),
            ct);

        var export = await databaseExporter.ExportAsync(
            new DatabaseExportDefinition(
                command.ExportEntireDatabase ? null : tables,
                excludeDataTables),
            ct);

        return new ExportDatabaseResult(
            NormalizeOutputFileName(command.OutputFileName),
            export.FileSize,
            export.Content);
    }

    public static IReadOnlyList<string> SanitizeTableNames(
        IReadOnlyCollection<string>? tables)
    {
        return tables?
            .Where(static table => !string.IsNullOrWhiteSpace(table))
            .Select(static table => table.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray()
            ?? [];
    }

    public static string NormalizeOutputFileName(string? requestedName)
    {
        var fallbackStem = $"chatapp-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}";

        if (string.IsNullOrWhiteSpace(requestedName))
        {
            return $"{fallbackStem}.dump";
        }

        var leafName = requestedName.Trim().Replace('\\', '/');
        leafName = leafName[(leafName.LastIndexOf('/') + 1)..];

        if (leafName.EndsWith(".dump", StringComparison.OrdinalIgnoreCase))
        {
            leafName = leafName[..^".dump".Length];
        }
        else
        {
            var extensionIndex = leafName.LastIndexOf('.');
            if (extensionIndex > 0)
            {
                leafName = leafName[..extensionIndex];
            }
        }

        var normalized = new StringBuilder(leafName.Length);
        var pendingSeparator = false;

        foreach (var character in leafName)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingSeparator && normalized.Length > 0)
                {
                    normalized.Append('-');
                }

                normalized.Append(character);
                pendingSeparator = false;
            }
            else if (character is '-' or '_' || char.IsWhiteSpace(character))
            {
                pendingSeparator = normalized.Length > 0;
            }
        }

        var stem = normalized.ToString();
        if (stem.Length > MaxFileNameStemLength)
        {
            stem = stem[..MaxFileNameStemLength].TrimEnd('-');
        }

        if (string.IsNullOrEmpty(stem))
        {
            stem = fallbackStem;
        }

        return $"{stem}.dump";
    }

    private async Task ValidateTableNamesAsync(
        IEnumerable<string> tables,
        CancellationToken ct)
    {
        var requestedTables = tables.ToArray();
        if (requestedTables.Length == 0)
        {
            return;
        }

        var availableTables = await tableReader.GetTablesAsync(ct);
        var availableNames = availableTables
            .Select(static table => table.TableName)
            .ToHashSet(StringComparer.Ordinal);
        var invalidTables = requestedTables
            .Where(table => !availableNames.Contains(table))
            .ToArray();

        if (invalidTables.Length > 0)
        {
            throw new InvalidRequestException(
                $"Unknown database tables: {string.Join(", ", invalidTables)}.");
        }
    }
}

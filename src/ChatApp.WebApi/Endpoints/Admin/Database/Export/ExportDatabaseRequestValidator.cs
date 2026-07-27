using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Admin.Database.Export;

public sealed class ExportDatabaseRequestValidator
    : Validator<ExportDatabaseRequest>
{
    public ExportDatabaseRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.OutputFileName)
            .MaximumLength(120);

        RuleFor(request => request.Tables)
            .NotNull();

        RuleFor(request => request.ExcludeDataTables)
            .NotNull();

        RuleFor(request => request.Tables)
            .Empty()
            .When(request => request.ExportEntireDatabase)
            .WithMessage(
                "Tables must be empty when exporting the entire database.");

        RuleFor(request => request.Tables)
            .NotEmpty()
            .When(request => !request.ExportEntireDatabase)
            .WithMessage("At least one table must be selected.");

        RuleForEach(request => request.Tables)
            .Must(static table => !string.IsNullOrWhiteSpace(table))
            .When(request => request.Tables is not null)
            .WithMessage("Table names must not be empty.");

        RuleForEach(request => request.ExcludeDataTables)
            .Must(static table => !string.IsNullOrWhiteSpace(table))
            .When(request => request.ExcludeDataTables is not null)
            .WithMessage("Excluded-data table names must not be empty.");

        RuleFor(request => request.Tables)
            .Must(static tables => HasUniqueNames(tables))
            .When(request => request.Tables is not null)
            .WithMessage("Table names must be unique.");

        RuleFor(request => request.ExcludeDataTables)
            .Must(static tables => HasUniqueNames(tables))
            .When(request => request.ExcludeDataTables is not null)
            .WithMessage("Excluded-data table names must be unique.");

        RuleFor(request => request)
            .Must(static request => AreExcludedTablesSelected(request))
            .When(request =>
                request.Tables is not null &&
                request.ExcludeDataTables is not null)
            .WithMessage(
                "Excluded-data tables must also be selected for export.");
    }

    private static bool HasUniqueNames(IReadOnlyCollection<string> tables)
    {
        if (tables.Any(string.IsNullOrWhiteSpace))
        {
            return false;
        }

        return tables
            .Select(static table => table.Trim())
            .Distinct(StringComparer.Ordinal)
            .Count() == tables.Count;
    }

    private static bool AreExcludedTablesSelected(
        ExportDatabaseRequest request)
    {
        if (request.ExportEntireDatabase)
        {
            return true;
        }

        var selectedTables = request.Tables
            .Where(static table => !string.IsNullOrWhiteSpace(table))
            .Select(static table => table.Trim())
            .ToHashSet(StringComparer.Ordinal);

        return request.ExcludeDataTables.All(excluded =>
            !string.IsNullOrWhiteSpace(excluded) &&
            selectedTables.Contains(excluded.Trim()));
    }
}

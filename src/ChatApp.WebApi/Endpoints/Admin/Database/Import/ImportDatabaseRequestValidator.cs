using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Admin.Database.Import;

public sealed class ImportDatabaseRequestValidator
    : Validator<ImportDatabaseRequest>
{
    public ImportDatabaseRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.File)
            .NotNull().WithMessage("File is required.")
            .Must(f => f.Length > 0).WithMessage("File cannot be empty.");

        RuleFor(request => request.File.FileName)
            .NotNull().WithMessage("File is required.")
            .Must(f => f.EndsWith(
                ".dump",
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("Only .dump file is accepted.");
    }
}

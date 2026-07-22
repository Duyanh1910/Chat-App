using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Diagnostic.AuditLog.Show;

public sealed class ShowAuditLogRequestValidator : Validator<ShowAuditLogRequest>
{
    public ShowAuditLogRequestValidator()
    {
        RuleFor(request => request.AuditLogId)
            .NotEmpty()
            .WithMessage("AuditLogId cannot be empty");
    }
}

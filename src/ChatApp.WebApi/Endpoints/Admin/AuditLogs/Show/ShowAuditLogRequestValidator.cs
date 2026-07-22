using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Show;

public sealed class ShowAuditLogRequestValidator : Validator<ShowAuditLogRequest>
{
    public ShowAuditLogRequestValidator()
    {
        RuleFor(request => request.AuditLogId)
            .NotEmpty()
            .WithMessage("AuditLogId cannot be empty");
    }
}

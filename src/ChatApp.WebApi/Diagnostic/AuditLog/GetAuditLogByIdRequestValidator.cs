using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

public sealed class GetAuditLogByIdRequestValidator : Validator<GetAuditLogByIdRequest>
{
    public GetAuditLogByIdRequestValidator()
    {
        RuleFor(request => request.AuditLogId)
            .NotEmpty()
            .WithMessage("AuditLogId cannot be empty");
    }
}

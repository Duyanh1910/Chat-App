using FastEndpoints;
using FluentValidation;
using ChatApp.Domain.Entities;
using AuditLogEntity = ChatApp.Domain.Entities.AuditLog;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

public sealed class ListAuditLogRequestValidator : Validator<ListAuditLogRequest>
{
    public ListAuditLogRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.EventType)
            .IsInEnum()
            .When(request => request.EventType.HasValue)
            .WithMessage("EventType is invalid");

        RuleFor(request => request.UserId)
            .Must(value => value is null || value != Guid.Empty)
            .WithMessage("UserId cannot be empty");

        RuleFor(request => request.Username)
            .Must(value => value is null || !string.IsNullOrWhiteSpace(value))
            .WithMessage("Username cannot be empty")
            .MaximumLength(User.UsernameMaxLength)
            .WithMessage($"Username cannot exceed {User.UsernameMaxLength} characters");

        RuleFor(request => request.AuditableType)
            .Must(value => value is null || !string.IsNullOrWhiteSpace(value))
            .WithMessage("AuditableType cannot be empty")
            .MaximumLength(AuditLogEntity.AuditableTypeMaxLength)
            .WithMessage($"AuditableType cannot exceed {AuditLogEntity.AuditableTypeMaxLength} characters");

        RuleFor(request => request.AuditableType)
            .NotEmpty()
            .When(request => request.AuditableId.HasValue)
            .WithMessage("AuditableType is required when AuditableId is provided");

        RuleFor(request => request.AuditableId)
            .Must(value => value is null || value != Guid.Empty)
            .WithMessage("AuditableId cannot be empty");

        RuleFor(request => request.Action)
            .Must(value => value is null || !string.IsNullOrWhiteSpace(value))
            .WithMessage("Action cannot be empty")
            .MaximumLength(AuditLogEntity.ActionMaxLength)
            .WithMessage($"Action cannot exceed {AuditLogEntity.ActionMaxLength} characters");

        RuleFor(request => request.TraceId)
            .Must(value => value is null || !string.IsNullOrWhiteSpace(value))
            .WithMessage("TraceId cannot be empty")
            .MaximumLength(AuditLogEntity.TraceIdMaxLength)
            .WithMessage($"TraceId cannot exceed {AuditLogEntity.TraceIdMaxLength} characters");

        RuleFor(request => request)
            .Must(request => !request.From.HasValue || !request.To.HasValue || request.From <= request.To)
            .WithMessage("From must be earlier than or equal to To");

        RuleFor(request => request.Limit)
            .InclusiveBetween(1, 100)
            .WithMessage("Limit must be between 1 and 100");

        RuleFor(request => request.Offset)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Offset must be greater than or equal to 0");
    }
}

using FastEndpoints;
using FluentValidation;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Common.Pagination;
using AuditLogEntity = ChatApp.Domain.Entities.AuditLog;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Index;

public sealed class IndexAuditLogsRequestValidator : Validator<IndexAuditLogsRequest>
{
    public IndexAuditLogsRequestValidator()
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

        this.AddPaginationRules();
    }
}

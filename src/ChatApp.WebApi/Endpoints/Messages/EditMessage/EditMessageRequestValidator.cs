using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.EditMessage;

public sealed class EditMessageRequestValidator : Validator<EditMessageRequest>
{
    public EditMessageRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.MessageId)
            .NotEmpty();

        RuleFor(request => request.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content))
            .WithMessage("Message content cannot be empty.")
            .MaximumLength(Message.ContentMaxLength);
    }
}

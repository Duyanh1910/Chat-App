using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.RenameConversation;

public sealed class RenameConversationRequestValidator : Validator<RenameConversationRequest>
{
    public RenameConversationRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(Conversation.NameMaxLength);
    }
}

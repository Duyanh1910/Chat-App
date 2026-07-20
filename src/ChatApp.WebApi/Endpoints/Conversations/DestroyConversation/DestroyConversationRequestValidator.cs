using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.DestroyConversation;

public sealed class DestroyConversationRequestValidator : Validator<DestroyConversationRequest>
{
    public DestroyConversationRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();
    }
}

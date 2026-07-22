using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Destroy;

public sealed class DestroyConversationParticipantRequestValidator
    : Validator<DestroyConversationParticipantRequest>
{
    public DestroyConversationParticipantRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.TargetUserId)
            .NotEmpty();
    }
}

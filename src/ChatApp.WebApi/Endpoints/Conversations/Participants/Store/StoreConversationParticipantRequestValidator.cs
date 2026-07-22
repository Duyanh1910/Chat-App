using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Store;

public sealed class StoreConversationParticipantRequestValidator
    : Validator<StoreConversationParticipantRequest>
{
    public StoreConversationParticipantRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.UserId)
            .NotEmpty();
    }
}

using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Store;

public sealed class StoreConversationInvitationRequestValidator
    : Validator<StoreConversationInvitationRequest>
{
    public StoreConversationInvitationRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.ExpiresAt)
            .Must(expiresAt => expiresAt is null || expiresAt > DateTimeOffset.UtcNow)
            .WithMessage("Expire time must be greater than now");

        RuleFor(request => request.MaxUses)
            .Must(maxUses => maxUses is null || maxUses > 0)
            .WithMessage("Max uses must be greater than zero");
    }
}

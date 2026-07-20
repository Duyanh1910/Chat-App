using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.LeaveConversation;

public sealed class LeaveConversationRequestValidator : Validator<LeaveConversationRequest>
{
    public LeaveConversationRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.TransferOwnershipToUserId)
            .NotEqual(Guid.Empty)
            .When(request => request.TransferOwnershipToUserId.HasValue);
    }
}

using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.KickConversationMember;

public sealed class KickConversationMemberRequestValidator : Validator<KickConversationMemberRequest>
{
    public KickConversationMemberRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.TargetUserId)
            .NotEmpty();
    }
}

using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Join;

public sealed class JoinInvitationLinkRequestValidator : Validator<JoinInvitationLinkRequest>
{
    public JoinInvitationLinkRequestValidator()
    {
        RuleFor(request => request.Token)
            .NotEmpty();
    }
}

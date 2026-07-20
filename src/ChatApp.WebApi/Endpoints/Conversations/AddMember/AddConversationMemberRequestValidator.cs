using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.AddMember;

public sealed class AddConversationMemberRequestValidator : Validator<AddConversationMemberRequest>
{
    public AddConversationMemberRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.UserId)
            .NotEmpty();
    }
}

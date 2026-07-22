using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.Show;

public sealed class ShowConversationRequestValidator : Validator<ShowConversationRequest>
{
    public ShowConversationRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();
    }
}

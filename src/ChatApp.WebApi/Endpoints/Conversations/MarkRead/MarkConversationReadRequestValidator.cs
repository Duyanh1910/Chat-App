using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.MarkRead;

public sealed class MarkConversationReadRequestValidator : Validator<MarkConversationReadRequest>
{
    public MarkConversationReadRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();
    }
}

using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.GetById;

public sealed class GetConversationByIdRequestValidator : Validator<GetConversationByIdRequest>
{
    public GetConversationByIdRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();
    }
}

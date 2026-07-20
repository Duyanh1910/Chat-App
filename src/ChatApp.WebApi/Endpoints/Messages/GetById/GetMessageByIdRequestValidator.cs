using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.GetById;

public sealed class GetMessageByIdRequestValidator : Validator<GetMessageByIdRequest>
{
    public GetMessageByIdRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.MessageId)
            .NotEmpty();
    }
}

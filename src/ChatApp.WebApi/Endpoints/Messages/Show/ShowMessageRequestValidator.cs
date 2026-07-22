using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.Show;

public sealed class ShowMessageRequestValidator : Validator<ShowMessageRequest>
{
    public ShowMessageRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.MessageId)
            .NotEmpty();
    }
}

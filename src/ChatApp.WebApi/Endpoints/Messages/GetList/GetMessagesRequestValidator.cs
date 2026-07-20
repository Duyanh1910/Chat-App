using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.GetList;

public sealed class GetMessagesRequestValidator : Validator<GetMessagesRequest>
{
    public GetMessagesRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.Limit)
            .InclusiveBetween(1, 100);

        RuleFor(request => request.Cursor)
            .Must(cursor => MessageCursorCodec.TryDecode(cursor, out _))
            .When(request => request.Cursor is not null)
            .WithMessage("Cursor is invalid.");
    }
}

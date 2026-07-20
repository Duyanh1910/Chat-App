using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.Reactions;

public sealed class SetReactionRequestValidator : Validator<SetReactionRequest>
{
    public SetReactionRequestValidator()
    {
        RuleFor(request => request.ConversationId).NotEmpty();
        RuleFor(request => request.MessageId).NotEmpty();
        RuleFor(request => request.Emoji)
            .Must(MessageReaction.SupportedEmojis.Contains)
            .WithMessage("Emoji is not supported.");
    }
}

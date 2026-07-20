using FastEndpoints;

namespace ChatApp.Application.Messages.Commands.SetReaction;

public sealed record SetReactionCommand(
    Guid ConversationId,
    Guid MessageId,
    Guid UserId,
    string Emoji,
    bool IsSelected)
    : ICommand<ReactionUpdateResult>;

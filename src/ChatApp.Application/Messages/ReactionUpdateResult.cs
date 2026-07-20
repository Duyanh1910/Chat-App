namespace ChatApp.Application.Messages;

public sealed record ReactionUpdateResult(
    Guid ConversationId,
    Guid MessageId,
    IReadOnlyCollection<MessageReactionResult> Reactions);

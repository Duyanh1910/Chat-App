namespace ChatApp.Application.Conversations.Commands.MarkConversationRead;

public sealed record MarkConversationReadResult(
    Guid ConversationId,
    Guid? LastReadMessageId);

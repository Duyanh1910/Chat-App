namespace ChatApp.Application.Conversations.Commands.RenameConversation;

public sealed record RenameConversationResult(
    Guid ConversationId,
    string Name,
    DateTimeOffset UpdatedAt);

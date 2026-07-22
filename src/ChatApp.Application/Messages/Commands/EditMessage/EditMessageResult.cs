namespace ChatApp.Application.Messages.Commands.EditMessage;

public sealed record EditMessageResult(
    Guid ConversationId,
    Guid MessageId,
    Guid UserId,
    string Content,
    DateTimeOffset UpdatedAt);

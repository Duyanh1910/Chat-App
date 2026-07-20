namespace ChatApp.Application.Messages.Commands.EditMessage;

public record EditMessageResult(
    Guid ConversationId,
    Guid MessageId,
    string Content);
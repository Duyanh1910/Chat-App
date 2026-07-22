using FastEndpoints;

namespace ChatApp.Application.Messages.Commands.EditMessage;

public sealed record EditMessageCommand(
    Guid ConversationId,
    Guid MessageId,
    Guid UserId,
    string Content)
    : ICommand<EditMessageResult>;

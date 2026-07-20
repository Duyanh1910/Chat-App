using FastEndpoints;

namespace ChatApp.Application.Messages.Commands.EditMessage;

public sealed record EditMessageCommand (
    Guid ConversationId,
    Guid MessageId,
    string Content
    ): ICommand<EditMessageResult>;
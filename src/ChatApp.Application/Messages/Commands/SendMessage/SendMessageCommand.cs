using FastEndpoints;

namespace ChatApp.Application.Messages.Commands.SendMessage;

public sealed record SendMessageCommand(
    Guid ConversationId,
    Guid SenderId,
    string? Content,
    Guid? ReplyToMessageId,
    IReadOnlyCollection<MessageAttachmentUpload> Attachments)
    : ICommand<MessageResult>;

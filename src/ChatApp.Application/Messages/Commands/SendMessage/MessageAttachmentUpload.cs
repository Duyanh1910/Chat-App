namespace ChatApp.Application.Messages.Commands.SendMessage;

public sealed record MessageAttachmentUpload(
    Stream Content,
    string FileName,
    string ContentType,
    long FileSize,
    string Extension);

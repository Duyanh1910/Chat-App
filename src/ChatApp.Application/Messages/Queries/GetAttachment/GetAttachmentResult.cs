namespace ChatApp.Application.Messages.Queries.GetAttachment;

public sealed record GetAttachmentResult(
    string StorageKey,
    string FileName,
    string ContentType,
    long FileSize);

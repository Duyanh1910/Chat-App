namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed record GetConversationAttachmentsItem(
    Guid Id,
    Guid MessageId,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset CreatedAt);

namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed record GetConversationAttachmentsResult(
    IReadOnlyCollection<GetConversationAttachmentsItem> Items,
    int Limit,
    int Offset,
    int Total
);

public sealed record GetConversationAttachmentsItem(
    Guid Id,
    Guid MessageId,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset CreatedAt);

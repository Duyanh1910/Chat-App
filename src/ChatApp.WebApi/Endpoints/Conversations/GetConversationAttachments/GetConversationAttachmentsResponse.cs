namespace ChatApp.WebApi.Endpoints.Conversations.GetConversationAttachments;

/// <summary>Represents attachment metadata in a conversation attachment list.</summary>
public sealed record GetConversationAttachmentsItemResponse(
    Guid Id,
    Guid MessageId,
    string FileName,
    string ContentType,
    long FileSize,
    string DownloadUrl,
    DateTimeOffset CreatedAt);

/// <summary>A page of attachments belonging to a conversation.</summary>
public sealed record GetConversationAttachmentsResponse(
    IReadOnlyCollection<GetConversationAttachmentsItemResponse> Items,
    int Limit,
    int Offset,
    int Total);

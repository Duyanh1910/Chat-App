namespace ChatApp.WebApi.Endpoints.Conversations.Attachments.Index;

/// <summary>Represents attachment metadata in a conversation attachment list.</summary>
public sealed record ConversationAttachmentResponse(
    Guid Id,
    Guid MessageId,
    string FileName,
    string ContentType,
    long FileSize,
    string DownloadUrl,
    DateTimeOffset CreatedAt);

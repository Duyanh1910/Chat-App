namespace ChatApp.WebApi.Endpoints.Conversations.GetConversationAttachments;

/// <summary>Route and pagination values for retrieving conversation attachments.</summary>
public sealed record GetConversationAttachmentsRequest
{
    public Guid ConversationId { get; init; }

    public int Limit { get; init; } = 10;

    public int Offset { get; init; }
}

namespace ChatApp.WebApi.Endpoints.Conversations.MarkRead;

/// <summary>Route values for marking a conversation as read.</summary>
public sealed record MarkConversationReadRequest
{
    public Guid ConversationId { get; init; }
}

/// <summary>Represents the authenticated user's current conversation read position.</summary>
public sealed record MarkConversationReadResponse(
    Guid ConversationId,
    Guid? LastReadMessageId);

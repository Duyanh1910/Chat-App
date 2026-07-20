namespace ChatApp.WebApi.Endpoints.Conversations.DestroyConversation;

/// <summary>Route values for deleting a group conversation.</summary>
public sealed record DestroyConversationRequest
{
    public Guid ConversationId { get; init; }
}

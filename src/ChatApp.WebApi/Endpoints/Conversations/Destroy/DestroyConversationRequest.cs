namespace ChatApp.WebApi.Endpoints.Conversations.Destroy;

/// <summary>Route values for deleting a group conversation.</summary>
public sealed record DestroyConversationRequest
{
    public Guid ConversationId { get; init; }
}

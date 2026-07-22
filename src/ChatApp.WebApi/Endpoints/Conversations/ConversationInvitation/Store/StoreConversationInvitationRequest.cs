namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Store;

/// <summary>Route and body values for creating a conversation invitation link.</summary>
public sealed record StoreConversationInvitationRequest
{
    public Guid ConversationId { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }

    public int? MaxUses { get; init; }
}

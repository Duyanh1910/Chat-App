namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.CreateLink;

/// <summary>Route and body values for creating a conversation invitation link.</summary>
public sealed record CreateInvitationLinkRequest
{
    public Guid ConversationId { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }

    public int? MaxUses { get; init; }
}

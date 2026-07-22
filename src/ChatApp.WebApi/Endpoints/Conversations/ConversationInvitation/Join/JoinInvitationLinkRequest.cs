namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Join;

/// <summary>Route values for joining a group conversation through an invitation link.</summary>
public sealed record JoinInvitationLinkRequest
{
    public string Token { get; init; } = string.Empty;
}

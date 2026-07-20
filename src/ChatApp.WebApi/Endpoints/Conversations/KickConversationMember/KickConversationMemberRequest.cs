namespace ChatApp.WebApi.Endpoints.Conversations.KickConversationMember;

/// <summary>Route values for removing a participant from a group conversation.</summary>
public sealed record KickConversationMemberRequest
{
    public Guid ConversationId { get; init; }

    public Guid TargetUserId { get; init; }
}

namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Destroy;

/// <summary>Route values for removing a participant from a group conversation.</summary>
public sealed record DestroyConversationParticipantRequest
{
    public Guid ConversationId { get; init; }

    public Guid TargetUserId { get; init; }
}

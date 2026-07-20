namespace ChatApp.WebApi.Endpoints.Conversations.LeaveConversation;

/// <summary>Route and query values for leaving a conversation.</summary>
public sealed record LeaveConversationRequest
{
    public Guid ConversationId { get; init; }

    public Guid? TransferOwnershipToUserId { get; init; }
}

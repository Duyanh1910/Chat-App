namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Store;

/// <summary>Payload for adding a member to a group conversation.</summary>
public sealed record StoreConversationParticipantRequest
{
    public Guid ConversationId { get; init; }

    public Guid UserId { get; init; }
}

/// <summary>Represents a participant added to a group conversation.</summary>
public sealed record StoreConversationParticipantResponse(
    Guid Id,
    string Username,
    Domain.Enums.ConversationRole Role,
    DateTimeOffset JoinedAt);

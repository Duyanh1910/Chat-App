using ChatApp.Domain.Entities;

namespace ChatApp.WebApi.Endpoints.Conversations.Create;

/// <summary>Payload for creating a direct or group conversation.</summary>
public sealed record CreateConversationRequest
{
    public ConversationType Type { get; init; }

    public string? Name { get; init; }

    public IReadOnlyCollection<Guid> ParticipantIds { get; init; } = [];
}

using ChatApp.Domain.Entities;

namespace ChatApp.WebApi.Endpoints.Conversations.RenameConversation;

/// <summary>Payload for renaming a group conversation.</summary>
public sealed record RenameConversationRequest
{
    public Guid ConversationId { get; init; }

    public string Name { get; init; } = string.Empty;
}

/// <summary>Represents the updated group conversation name.</summary>
public sealed record RenameConversationResponse(
    Guid ConversationId,
    string Name,
    DateTimeOffset UpdatedAt);

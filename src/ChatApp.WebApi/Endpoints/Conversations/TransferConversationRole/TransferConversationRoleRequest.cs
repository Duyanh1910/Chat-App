using ChatApp.Domain.Enums;

namespace ChatApp.WebApi.Endpoints.Conversations.TransferConversationRole;

/// <summary>Payload for changing a participant's role in a group conversation.</summary>
public sealed record TransferConversationRoleRequest
{
    public Guid ConversationId { get; init; }

    public Guid TargetUserId { get; init; }

    public ConversationRole Role { get; init; }
}

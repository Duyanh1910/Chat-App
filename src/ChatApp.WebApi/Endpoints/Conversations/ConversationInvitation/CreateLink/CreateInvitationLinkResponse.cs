using ChatApp.Domain.Enums;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.CreateLink;

/// <summary>Represents a newly created open invitation link.</summary>
public sealed record CreateInvitationLinkResponse(
    Guid Id,
    Guid ConversationId,
    Guid InvitedByUserId,
    string Token,
    string InvitationUrl,
    InvitationStatus Status,
    DateTimeOffset ExpiresAt,
    int? MaxUses,
    int UsesCount,
    DateTimeOffset CreatedAt);

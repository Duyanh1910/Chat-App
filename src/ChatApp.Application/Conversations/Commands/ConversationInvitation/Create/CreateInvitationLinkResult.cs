using ChatApp.Domain.Enums;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Create;

public sealed record CreateInvitationLinkResult(
    Guid Id,
    Guid ConversationId,
    Guid InvitedByUserId,
    string Token,
    InvitationStatus Status,
    DateTimeOffset ExpiresAt,
    int? MaxUses,
    int UsesCount,
    DateTimeOffset CreatedAt);

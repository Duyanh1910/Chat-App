using ChatApp.Domain.Enums;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Join;

/// <summary>Represents the participant created by accepting an invitation link.</summary>
public sealed record JoinInvitationLinkResponse(
    Guid ConversationId,
    Guid UserId,
    ConversationRole Role,
    DateTimeOffset JoinedAt);

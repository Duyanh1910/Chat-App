using ChatApp.Domain.Enums;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Join;

public sealed record JoinInvitationLinkResult(
    Guid ConversationId,
    Guid UserId,
    ConversationRole Role,
    DateTimeOffset JoinedAt);

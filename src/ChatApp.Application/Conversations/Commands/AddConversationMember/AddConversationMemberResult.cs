using ChatApp.Domain.Enums;

namespace ChatApp.Application.Conversations.Commands.AddConversationMember;

public sealed record AddConversationMemberResult(
    Guid ConversationId,
    Guid UserId,
    string Username,
    ConversationRole Role,
    DateTimeOffset JoinedAt);

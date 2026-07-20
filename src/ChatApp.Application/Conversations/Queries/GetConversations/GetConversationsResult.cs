using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;

namespace ChatApp.Application.Conversations.Queries.GetConversations;

public sealed record GetConversationsResult(
    Guid Id,
    string? Name,
    ConversationType Type,
    Guid CreatorId,
    IReadOnlyCollection<ConversationParticipantResult> Participants,
    ConversationLastMessageResult? LastMessage,
    Guid? LastReadMessageId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ConversationParticipantResult(
    Guid Id,
    string Username,
    ConversationRole Role);

public sealed record ConversationLastMessageResult(
    Guid Id,
    Guid SenderId,
    string SenderUsername,
    string Content,
    MessageType Type,
    bool HasAttachments,
    DateTimeOffset CreatedAt);

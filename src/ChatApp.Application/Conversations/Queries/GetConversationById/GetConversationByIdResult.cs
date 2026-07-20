using ChatApp.Domain.Entities;
using ChatApp.Application.Conversations.Queries.GetConversations;

namespace ChatApp.Application.Conversations.Queries.GetConversationById;

public sealed record GetConversationByIdResult(
    Guid Id,
    string? Name,
    ConversationType Type,
    Guid CreatorId,
    IReadOnlyCollection<ConversationParticipantResult> Participants,
    ConversationLastMessageResult? LastMessage,
    Guid? LastReadMessageId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

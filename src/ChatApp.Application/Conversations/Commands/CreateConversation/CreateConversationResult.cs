using ChatApp.Domain.Entities;
using ChatApp.Application.Conversations.Queries.GetConversations;

namespace ChatApp.Application.Conversations.Commands.CreateConversation;

public sealed record CreateConversationResult(
    Guid Id,
    string? Name,
    ConversationType Type,
    Guid CreatorId,
    IReadOnlyCollection<ConversationParticipantResult> Participants,
    DateTimeOffset CreatedAt);

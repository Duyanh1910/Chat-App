using ChatApp.Domain.Entities;
using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.CreateConversation;

public sealed record CreateConversationCommand(
    ConversationType Type,
    Guid CreatedById,
    string? Name,
    IReadOnlyCollection<Guid> ParticipantIds)
    : ICommand<CreateConversationResult>;

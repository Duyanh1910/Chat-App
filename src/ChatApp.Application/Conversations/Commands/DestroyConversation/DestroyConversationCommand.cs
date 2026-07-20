using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.DestroyConversation;

public sealed record DestroyConversationCommand(
    Guid ConversationId,
    Guid RequestedByUserId)
    : ICommand<DestroyConversationResult>;

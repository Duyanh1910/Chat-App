using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.LeaveConversation;

public sealed record LeaveConversationCommand(
    Guid ConversationId,
    Guid UserId,
    Guid? TransferOwnershipToUserId)
    : ICommand<LeaveConversationResult>;

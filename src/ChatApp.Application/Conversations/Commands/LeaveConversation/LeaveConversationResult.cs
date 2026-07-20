namespace ChatApp.Application.Conversations.Commands.LeaveConversation;

public sealed record LeaveConversationResult(
    Guid ConversationId,
    Guid UserId,
    Guid? TransferOwnershipToUserId);

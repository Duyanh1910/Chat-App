using ChatApp.Domain.Enums;

namespace ChatApp.Application.Conversations.Commands.TransferConversationRole;

public sealed record TransferConversationRoleResult(
    Guid ConversationId,
    Guid RequestedByUserId,
    Guid TargetUserId,
    ConversationRole PreviousRole,
    ConversationRole Role);

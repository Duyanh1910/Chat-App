using ChatApp.Domain.Enums;
using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.TransferConversationRole;

public sealed record TransferConversationRoleCommand(
    Guid ConversationId,
    Guid RequestedByUserId,
    Guid TargetUserId,
    ConversationRole Role)
    : ICommand<TransferConversationRoleResult>;

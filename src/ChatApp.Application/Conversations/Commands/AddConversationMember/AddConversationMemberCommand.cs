using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.AddConversationMember;

public sealed record AddConversationMemberCommand(
    Guid ConversationId,
    Guid RequestedByUserId,
    Guid TargetUserId)
    : ICommand<AddConversationMemberResult>;

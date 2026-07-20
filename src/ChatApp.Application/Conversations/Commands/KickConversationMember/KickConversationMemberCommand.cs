using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.KickConversationMember;

public sealed record KickConversationMemberCommand(
    Guid ConversationId,
    Guid UserId,
    Guid TargetUserId)
    : ICommand<KickConversationMemberResult>;

namespace ChatApp.Application.Conversations.Commands.KickConversationMember;

public sealed record KickConversationMemberResult(
    Guid ConversationId,
    Guid TargetUserId);

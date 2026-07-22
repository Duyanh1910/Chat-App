using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Join;

public sealed record JoinInvitationLinkCommand(
    string Token,
    Guid RequestedByUserId)
    : ICommand<JoinInvitationLinkResult>;

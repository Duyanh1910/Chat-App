

using FastEndpoints;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Create;

public sealed record CreateInvitationLinkCommand
(Guid ConversationId,
    Guid RequestedByUserId,
    DateTimeOffset? ExpiresAt,
    int? MaxUses) : ICommand<CreateInvitationLinkResult>;
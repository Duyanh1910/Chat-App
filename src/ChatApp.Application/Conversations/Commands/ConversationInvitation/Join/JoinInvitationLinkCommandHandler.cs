using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Services;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Join;

public sealed class JoinInvitationLinkCommandHandler(IApplicationDbContext db)
    : ICommandHandler<JoinInvitationLinkCommand, JoinInvitationLinkResult>
{
    public async Task<JoinInvitationLinkResult> ExecuteAsync(
        JoinInvitationLinkCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
        {
            throw new InvalidRequestException("Invitation token is required.");
        }

        var now = DateTimeOffset.UtcNow;
        var hashed = InviteTokenService.Hash(command.Token);

        var invitation = await db.ConversationInvitations
            .SingleOrDefaultAsync(
                candidate => candidate.Token == hashed,
                cancellationToken);

        if (invitation is null)
        {
            throw new ResourceNotFoundException("Invitation not found.");
        }

        if (invitation.Status == InvitationStatus.Open &&
            invitation.ExpiresAt <= now)
        {
            invitation.MarkExpired(now);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidRequestException("Invitation expired.");
        }

        if (!invitation.CanUse(now))
        {
            throw new InvalidRequestException("Invitation is not available.");
        }

        var isParticipant = await db.ConversationParticipants
            .AsNoTracking()
            .AnyAsync(
                participant =>
                    participant.ConversationId == invitation.ConversationId &&
                    participant.UserId == command.RequestedByUserId,
                cancellationToken);

        if (isParticipant)
        {
            throw new ResourceConflictException("User already in this conversation group.");
        }

        var participant = new ConversationParticipant(
            invitation.ConversationId,
            command.RequestedByUserId,
            ConversationRole.Member);

        db.ConversationParticipants.Add(participant);
        invitation.MarkUsed(now);
        await db.SaveChangesAsync(cancellationToken);

        return new JoinInvitationLinkResult(
            invitation.ConversationId,
            command.RequestedByUserId,
            participant.Role,
            participant.JoinedAt);
    }
}

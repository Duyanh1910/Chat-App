using ChatApp.Domain.Entities;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Services;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.ConversationInvitation.Create;

public sealed class CreateInvitationLinkCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<CreateInvitationLinkCommand, CreateInvitationLinkResult>
{
    public async Task<CreateInvitationLinkResult> ExecuteAsync(
        CreateInvitationLinkCommand command,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = command.ExpiresAt ?? now.AddDays(7);

        if (expiresAt <= now)
        {
            throw new InvalidRequestException("Invitation expiry must be in the future.");
        }

        if (command.MaxUses <= 0)
        {
            throw new InvalidRequestException("Max uses must be greater than zero when provided.");
        }

        var conversation = await db.Conversations
            .AsNoTracking()
            .Where(x => x.Id == command.ConversationId
                && x.Type == ConversationType.Group)
            .Include(x => x.Participants)
            .FirstOrDefaultAsync(cancellationToken);

        if (conversation is null)
        {
            throw new ResourceNotFoundException("Conversation not found");
        }

        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.RequestedByUserId,
            Role.AdminName,
            cancellationToken);
        var user = conversation.Participants
            .SingleOrDefault(x => x.UserId == command.RequestedByUserId);

        var hasPermission = isSystemAdmin ||
            user?.Role == ConversationRole.Admin ||
            user?.Role == ConversationRole.Owner;

        if (!hasPermission)
        {
            throw new ForbiddenOperationException("Forbidden");
        }

        string token;
        string hashed;

        do
        {
            token = InviteTokenService.Generate();
            hashed = InviteTokenService.Hash(token);
        } while (await db.ConversationInvitations.AnyAsync(
            invitation => invitation.Token == hashed,
            cancellationToken));

        var invitation = new Domain.Entities.ConversationInvitation(
            command.ConversationId,
            command.RequestedByUserId,
            hashed,
            expiresAt,
            command.MaxUses);

        db.ConversationInvitations.Add(invitation);
        await db.SaveChangesAsync(cancellationToken);

        return new CreateInvitationLinkResult(
            invitation.Id,
            invitation.ConversationId,
            invitation.InvitedByUserId,
            token,
            invitation.Status,
            invitation.ExpiresAt,
            invitation.MaxUses,
            invitation.UsesCount,
            invitation.CreatedAt);
    }
}

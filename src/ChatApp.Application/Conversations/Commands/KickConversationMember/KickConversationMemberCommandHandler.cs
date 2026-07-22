using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.KickConversationMember;

public sealed class KickConversationMemberCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<KickConversationMemberCommand, KickConversationMemberResult>
{
    public async Task<KickConversationMemberResult> ExecuteAsync(
        KickConversationMemberCommand command,
        CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations
            .Include(candidate => candidate.Participants)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == command.ConversationId,
                cancellationToken);

        if (conversation is null)
        {
            throw new ResourceNotFoundException("Conversation not found.");
        }

        if (conversation.Type != ConversationType.Group)
        {
            throw new InvalidRequestException("Members can only be removed from group conversations.");
        }

        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            cancellationToken);
        var requestingParticipant = conversation.Participants
            .SingleOrDefault(participant => participant.UserId == command.UserId);

        if (!isSystemAdmin &&
            requestingParticipant?.Role is not (ConversationRole.Owner or ConversationRole.Admin))
        {
            throw new ForbiddenOperationException("Only group owners and admins can remove members.");
        }

        if (command.TargetUserId == command.UserId)
        {
            throw new InvalidRequestException("Use the leave-conversation endpoint to remove yourself.");
        }

        var target = conversation.Participants
            .SingleOrDefault(participant => participant.UserId == command.TargetUserId);

        if (target is null)
        {
            throw new ResourceNotFoundException("The target participant was not found in the conversation.");
        }

        var canRemoveTarget = isSystemAdmin ||
            target.Role == ConversationRole.Member ||
            (requestingParticipant?.Role == ConversationRole.Owner &&
             target.Role == ConversationRole.Admin);

        if (!canRemoveTarget)
        {
            throw new ForbiddenOperationException("You do not have permission to remove this participant.");
        }

        db.ConversationParticipants.Remove(target);
        conversation.MarkActive();
        await db.SaveChangesAsync(cancellationToken);

        return new KickConversationMemberResult(command.ConversationId, command.TargetUserId);
    }
}

using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.AddConversationMember;

public sealed class AddConversationMemberCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<AddConversationMemberCommand, AddConversationMemberResult>
{
    public async Task<AddConversationMemberResult> ExecuteAsync(
        AddConversationMemberCommand command,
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
            throw new InvalidRequestException("Members can only be added to group conversations.");
        }

        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.RequestedByUserId,
            Role.AdminName,
            cancellationToken);
        var requestingParticipant = conversation.Participants.SingleOrDefault(
            participant => participant.UserId == command.RequestedByUserId);

        if (!isSystemAdmin &&
            requestingParticipant?.Role is not (ConversationRole.Owner or ConversationRole.Admin))
        {
            throw new ForbiddenOperationException("Only group owners and admins can add members.");
        }

        if (conversation.Participants.Any(participant => participant.UserId == command.TargetUserId))
        {
            throw new ResourceConflictException("The user is already a conversation participant.");
        }

        var user = await db.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == command.TargetUserId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.Username
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            throw new ResourceNotFoundException("The target user was not found.");
        }

        var participant = new ConversationParticipant(
            conversation.Id,
            user.Id,
            ConversationRole.Member);

        db.ConversationParticipants.Add(participant);
        conversation.MarkActive();
        await db.SaveChangesAsync(cancellationToken);

        return new AddConversationMemberResult(
            conversation.Id,
            user.Id,
            user.Username,
            participant.Role,
            participant.JoinedAt);
    }
}

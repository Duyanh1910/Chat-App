using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.DestroyConversation;

public sealed class DestroyConversationCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<DestroyConversationCommand, DestroyConversationResult>
{
    public async Task<DestroyConversationResult> ExecuteAsync(
        DestroyConversationCommand command,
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

        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.RequestedByUserId,
            Role.AdminName,
            cancellationToken);

        if (!isSystemAdmin && conversation.Type != ConversationType.Group)
        {
            throw new InvalidRequestException(
                "Only group conversations can be deleted. Leave a direct conversation instead.");
        }

        var requestingParticipant = conversation.Participants.SingleOrDefault(
            participant => participant.UserId == command.RequestedByUserId);

        if (!isSystemAdmin && requestingParticipant?.Role != ConversationRole.Owner)
        {
            throw new ForbiddenOperationException("Only the group owner can delete the conversation.");
        }

        db.Conversations.Remove(conversation);
        await db.SaveChangesAsync(cancellationToken);

        return new DestroyConversationResult(command.ConversationId);
    }
}

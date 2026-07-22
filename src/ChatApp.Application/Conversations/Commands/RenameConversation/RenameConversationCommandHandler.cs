using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.RenameConversation;

public sealed class RenameConversationCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<RenameConversationCommand, RenameConversationResult>
{
    public async Task<RenameConversationResult> ExecuteAsync(
        RenameConversationCommand command,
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

        if (conversation.Type != Domain.Entities.ConversationType.Group)
        {
            throw new InvalidRequestException("Only group conversations can be renamed.");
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
            throw new ForbiddenOperationException("Only group owners and admins can rename the conversation.");
        }

        conversation.Rename(command.Name);
        await db.SaveChangesAsync(cancellationToken);

        return new RenameConversationResult(
            conversation.Id,
            conversation.Name!,
            conversation.UpdatedAt);
    }
}

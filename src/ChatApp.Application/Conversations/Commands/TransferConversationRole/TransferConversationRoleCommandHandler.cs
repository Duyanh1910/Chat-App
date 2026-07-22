using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.TransferConversationRole;

public sealed class TransferConversationRoleCommandHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<TransferConversationRoleCommand, TransferConversationRoleResult>
{
    public async Task<TransferConversationRoleResult> ExecuteAsync(
        TransferConversationRoleCommand command,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.Role))
        {
            throw new InvalidRequestException("The requested conversation role is invalid.");
        }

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
            throw new InvalidRequestException("Roles can only be changed in group conversations.");
        }

        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.RequestedByUserId,
            Role.AdminName,
            cancellationToken);
        var requestingParticipant = conversation.Participants
            .SingleOrDefault(participant => participant.UserId == command.RequestedByUserId);

        if (!isSystemAdmin && requestingParticipant?.Role != ConversationRole.Owner)
        {
            throw new ForbiddenOperationException("Only the conversation owner can change participant roles.");
        }

        var targetParticipant = conversation.Participants
            .SingleOrDefault(participant => participant.UserId == command.TargetUserId);

        if (targetParticipant is null)
        {
            throw new ResourceNotFoundException("The target participant was not found in the conversation.");
        }

        if (!isSystemAdmin && targetParticipant.UserId == requestingParticipant!.UserId)
        {
            throw new InvalidRequestException("The owner cannot change their own role.");
        }

        var previousRole = targetParticipant.Role;

        if (previousRole == command.Role)
        {
            return CreateResult(command, previousRole);
        }

        if (command.Role == ConversationRole.Owner)
        {
            var currentOwner = conversation.Participants
                .SingleOrDefault(participant => participant.Role == ConversationRole.Owner);

            targetParticipant.ChangeRole(ConversationRole.Owner);
            currentOwner?.ChangeRole(ConversationRole.Admin);
        }
        else
        {
            if (previousRole == ConversationRole.Owner)
            {
                throw new InvalidRequestException(
                    "Transfer ownership before changing the current owner's role.");
            }

            targetParticipant.ChangeRole(command.Role);
        }

        conversation.MarkActive();
        await db.SaveChangesAsync(cancellationToken);

        return CreateResult(command, previousRole);
    }

    private static TransferConversationRoleResult CreateResult(
        TransferConversationRoleCommand command,
        ConversationRole previousRole)
    {
        return new TransferConversationRoleResult(
            command.ConversationId,
            command.RequestedByUserId,
            command.TargetUserId,
            previousRole,
            command.Role);
    }
}

using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.LeaveConversation;

public sealed class LeaveConversationCommandHandler(IApplicationDbContext db)
    : ICommandHandler<LeaveConversationCommand, LeaveConversationResult>
{
    public async Task<LeaveConversationResult> ExecuteAsync(
        LeaveConversationCommand command,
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

        var participant = conversation.Participants
            .SingleOrDefault(candidate => candidate.UserId == command.UserId);

        if (participant is null)
        {
            throw new ResourceNotFoundException("The authenticated user is not a conversation participant.");
        }

        var participantCount = conversation.Participants.Count;
        var isGroupOwner = conversation.Type == ConversationType.Group &&
            participant.Role == ConversationRole.Owner;

        if (isGroupOwner && participantCount > 1)
        {
            if (command.TransferOwnershipToUserId is null)
            {
                throw new InvalidRequestException(
                    "The owner must transfer ownership before leaving the group.");
            }

            if (command.TransferOwnershipToUserId == command.UserId)
            {
                throw new InvalidRequestException("Ownership cannot be transferred to the leaving owner.");
            }

            var successor = conversation.Participants.SingleOrDefault(
                candidate => candidate.UserId == command.TransferOwnershipToUserId);

            if (successor is null)
            {
                throw new ResourceNotFoundException(
                    "The new owner was not found in the conversation.");
            }

            successor.ChangeRole(ConversationRole.Owner);
        }
        else if (command.TransferOwnershipToUserId is not null)
        {
            throw new InvalidRequestException(
                "Only a group owner can transfer ownership while leaving.");
        }

        if (participantCount == 1)
        {
            db.Conversations.Remove(conversation);
        }
        else
        {
            db.ConversationParticipants.Remove(participant);
            conversation.MarkActive();
        }

        await db.SaveChangesAsync(cancellationToken);
        return new LeaveConversationResult(
            command.ConversationId,
            command.UserId,
            command.TransferOwnershipToUserId);
    }
}

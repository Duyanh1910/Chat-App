using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Conversations.Queries.GetConversations;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.CreateConversation;

public sealed class CreateConversationCommandHandler(IApplicationDbContext db)
    : ICommandHandler<CreateConversationCommand, CreateConversationResult>
{
    public async Task<CreateConversationResult> ExecuteAsync(
        CreateConversationCommand command,
        CancellationToken cancellationToken)
    {
        var participantIds = new[] { command.CreatedById }
            .Concat(command.ParticipantIds)
            .Distinct()
            .ToArray();

        var existingUsers = await db.Users
            .Where(user => participantIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.Username
            })
            .ToArrayAsync(cancellationToken);

        if (existingUsers.Length != participantIds.Length)
        {
            throw new ResourceNotFoundException("One or more conversation participants do not exist.");
        }

        var conversation = new Conversation(command.Type, command.CreatedById, command.Name);
        
        db.Conversations.Add(conversation);

        foreach (var participantId in participantIds)
        {
            var role = participantId == command.CreatedById && command.Type == ConversationType.Group
                ? ConversationRole.Owner
                : ConversationRole.Member;

            db.ConversationParticipants.Add(
                new ConversationParticipant(conversation.Id, participantId, role));
        }

        await db.SaveChangesAsync(cancellationToken);

        return new CreateConversationResult(
            conversation.Id,
            conversation.Name,
            conversation.Type,
            conversation.CreatedById,
            participantIds
                .Select(id => existingUsers.Single(user => user.Id == id))
                .Select(user => new ConversationParticipantResult(
                    user.Id,
                    user.Username,
                    user.Id == command.CreatedById && command.Type == ConversationType.Group
                        ? ConversationRole.Owner
                        : ConversationRole.Member))
                .ToArray(),
            conversation.CreatedAt);
    }
}

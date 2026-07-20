using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Commands.MarkConversationRead;

public sealed class MarkConversationReadCommandHandler(IApplicationDbContext db)
    : ICommandHandler<MarkConversationReadCommand, MarkConversationReadResult>
{
    public async Task<MarkConversationReadResult> ExecuteAsync(
        MarkConversationReadCommand command,
        CancellationToken cancellationToken)
    {
        var participant = await db.ConversationParticipants.SingleOrDefaultAsync(
            candidate =>
                candidate.ConversationId == command.ConversationId &&
                candidate.UserId == command.UserId,
            cancellationToken);

        if (participant is null)
        {
            throw new ResourceNotFoundException(
                "Conversation not found or the authenticated user is not a participant.");
        }

        var latestMessage = await db.Messages
            .Where(message => message.ConversationId == command.ConversationId)
            .OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestMessage is not null && participant.LastReadMessageId != latestMessage.Id)
        {
            participant.MarkAsRead(latestMessage);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new MarkConversationReadResult(
            command.ConversationId,
            latestMessage?.Id);
    }
}

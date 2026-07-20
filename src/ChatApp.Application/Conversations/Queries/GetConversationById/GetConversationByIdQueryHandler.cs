using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Conversations.Queries.GetConversations;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversationById;

public sealed class GetConversationByIdQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetConversationByIdQuery, GetConversationByIdResult?>
{
    public Task<GetConversationByIdResult?> ExecuteAsync(
        GetConversationByIdQuery command,
        CancellationToken cancellationToken)
    {
        return db.Conversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.Id == command.Id &&
                conversation.Participants.Any(participant => participant.UserId == command.UserId))
            .Select(conversation => new GetConversationByIdResult(
                conversation.Id,
                conversation.Name,
                conversation.Type,
                conversation.CreatedById,
                conversation.Participants
                    .OrderBy(participant => participant.JoinedAt)
                    .Select(participant => new ConversationParticipantResult(
                        participant.UserId,
                        participant.User.Username,
                        participant.Role))
                    .ToArray(),
                conversation.Messages
                    .OrderByDescending(message => message.CreatedAt)
                    .ThenByDescending(message => message.Id)
                    .Select(message => new ConversationLastMessageResult(
                        message.Id,
                        message.SenderId,
                        message.Sender.Username,
                        message.Content,
                        message.MessageType,
                        message.Attachments.Any(),
                        message.CreatedAt))
                    .FirstOrDefault(),
                conversation.Participants
                    .Where(participant => participant.UserId == command.UserId)
                    .Select(participant => participant.LastReadMessageId)
                    .Single(),
                conversation.CreatedAt,
                conversation.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

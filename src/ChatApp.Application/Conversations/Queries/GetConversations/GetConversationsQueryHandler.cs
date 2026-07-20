using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversations;

public sealed class GetConversationsQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetConversationsQuery, IReadOnlyCollection<GetConversationsResult>>
{
    public async Task<IReadOnlyCollection<GetConversationsResult>> ExecuteAsync(
        GetConversationsQuery command,
        CancellationToken cancellationToken)
    {
        return await db.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.Participants
                .Any(participant => participant.UserId == command.UserId))
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .Select(conversation => new GetConversationsResult(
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
            .ToArrayAsync(cancellationToken);
    }
}

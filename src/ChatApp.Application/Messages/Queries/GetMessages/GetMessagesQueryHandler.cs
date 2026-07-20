using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Messages.Services;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Messages.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    IApplicationDbContext db,
    IConversationAccessService conversationAccess)
    : ICommandHandler<GetMessagesQuery, GetMessagesResult?>
{
    public async Task<GetMessagesResult?> ExecuteAsync(
        GetMessagesQuery command,
        CancellationToken cancellationToken)
    {
        var isParticipant = await conversationAccess.IsParticipantAsync(
            command.ConversationId,
            command.UserId,
            cancellationToken);

        if (!isParticipant)
        {
            return null;
        }

        var query = db.Messages
            .AsNoTracking()
            .Where(message => message.ConversationId == command.ConversationId);

        if (command.Cursor is not null)
        {
            query = query.Where(message =>
                message.CreatedAt < command.Cursor.CreatedAt ||
                (message.CreatedAt == command.Cursor.CreatedAt &&
                 message.Id.CompareTo(command.Cursor.Id) < 0));
        }

        var descendingItems = await query
            .OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.Id)
            .Take(command.Limit + 1)
            .Select(MessageQueryProjection.ToResult())
            .ToArrayAsync(cancellationToken);

        var pageDescending = descendingItems.Take(command.Limit).ToArray();
        var items = pageDescending.Reverse().ToArray();
        MessagePageCursor? nextCursor = descendingItems.Length > command.Limit
            ? new MessagePageCursor(pageDescending[^1].CreatedAt, pageDescending[^1].Id)
            : null;

        return new GetMessagesResult(items, nextCursor);
    }
}

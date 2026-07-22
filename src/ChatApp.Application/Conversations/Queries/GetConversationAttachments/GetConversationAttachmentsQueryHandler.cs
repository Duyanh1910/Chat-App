using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Messages.Services;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed class GetConversationAttachmentsQueryHandler(
    IApplicationDbContext db,
    IConversationAccessService conversationAccess)
    : ICommandHandler<GetConversationAttachmentsQuery, GetConversationAttachmentsResult?>
{
    public async Task<GetConversationAttachmentsResult?> ExecuteAsync(
        GetConversationAttachmentsQuery command,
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

        var query = db.MessageAttachments
            .AsNoTracking()
            .Where(attachment => attachment.Message.ConversationId == command.ConversationId);

        var count = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(attachment => attachment.CreatedAt)
            .ThenByDescending(attachment => attachment.Id)
            .Skip(command.Offset)
            .Take(command.Limit)
            .Select(attachment => new GetConversationAttachmentsItem(
                attachment.Id,
                attachment.MessageId,
                attachment.FileName,
                attachment.ContentType,
                attachment.FileSize,
                attachment.CreatedAt))
            .ToArrayAsync(cancellationToken);

        return new GetConversationAttachmentsResult(
            items,
            command.Limit,
            command.Offset,
            count);
    }
}

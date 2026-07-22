using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Pagination;
using ChatApp.Application.Messages.Services;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed class GetConversationAttachmentsQueryHandler(
    IApplicationDbContext db,
    IConversationAccessService conversationAccess)
    : ICommandHandler<GetConversationAttachmentsQuery, PaginatedResult<GetConversationAttachmentsItem>?>
{
    public async Task<PaginatedResult<GetConversationAttachmentsItem>?> ExecuteAsync(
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
            .Skip((command.Page - 1) * command.PerPage)
            .Take(command.PerPage)
            .Select(attachment => new GetConversationAttachmentsItem(
                attachment.Id,
                attachment.MessageId,
                attachment.FileName,
                attachment.ContentType,
                attachment.FileSize,
                attachment.CreatedAt))
            .ToArrayAsync(cancellationToken);

        return new PaginatedResult<GetConversationAttachmentsItem>(
            items,
            command.Page,
            command.PerPage,
            count);
    }
}

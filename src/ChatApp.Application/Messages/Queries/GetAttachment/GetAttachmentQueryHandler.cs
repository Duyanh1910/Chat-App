using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Messages.Queries.GetAttachment;

public sealed class GetAttachmentQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetAttachmentQuery, GetAttachmentResult?>
{
    public Task<GetAttachmentResult?> ExecuteAsync(
        GetAttachmentQuery command,
        CancellationToken cancellationToken)
    {
        return db.MessageAttachments
            .AsNoTracking()
            .Where(attachment =>
                attachment.Id == command.AttachmentId &&
                attachment.MessageId == command.MessageId &&
                attachment.Message.ConversationId == command.ConversationId &&
                attachment.Message.Conversation.Participants.Any(
                    participant => participant.UserId == command.UserId))
            .Select(attachment => new GetAttachmentResult(
                attachment.StorageKey,
                attachment.FileName,
                attachment.ContentType,
                attachment.FileSize))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

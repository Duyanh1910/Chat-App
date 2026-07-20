using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Messages.Queries.GetMessageById;

public sealed class GetMessageByIdQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetMessageByIdQuery, MessageResult?>
{
    public Task<MessageResult?> ExecuteAsync(
        GetMessageByIdQuery command,
        CancellationToken cancellationToken)
    {
        return db.Messages
            .AsNoTracking()
            .Where(message =>
                message.Id == command.MessageId &&
                message.ConversationId == command.ConversationId &&
                message.Conversation.Participants.Any(
                    participant => participant.UserId == command.UserId))
            .Select(MessageQueryProjection.ToResult())
            .SingleOrDefaultAsync(cancellationToken);
    }
}

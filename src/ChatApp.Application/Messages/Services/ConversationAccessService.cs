using ChatApp.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Messages.Services;

public sealed class ConversationAccessService(IApplicationDbContext db)
    : IConversationAccessService
{
    public Task<bool> IsParticipantAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return db.ConversationParticipants
            .AsNoTracking()
            .AnyAsync(
                participant =>
                    participant.ConversationId == conversationId &&
                    participant.UserId == userId,
                cancellationToken);
    }
}

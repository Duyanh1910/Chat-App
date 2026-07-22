using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversations;

public sealed class GetConversationsQueryHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<GetConversationsQuery, IReadOnlyCollection<GetConversationsResult>>
{
    public async Task<IReadOnlyCollection<GetConversationsResult>> ExecuteAsync(
        GetConversationsQuery command,
        CancellationToken cancellationToken)
    {
#pragma warning disable CA1860 // Any() is translated to SQL EXISTS; Count would produce less efficient SQL.
        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            cancellationToken);
        var query = db.Conversations.AsNoTracking();
        if (!isSystemAdmin)
        {
            query = query.Where(conversation => conversation.Participants
                .Any(participant => participant.UserId == command.UserId));
        }

        return await query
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
                    .SingleOrDefault(),
                conversation.CreatedAt,
                conversation.UpdatedAt))
            .ToArrayAsync(cancellationToken);
#pragma warning restore CA1860
    }
}

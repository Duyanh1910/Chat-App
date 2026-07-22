using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Domain.Entities;
using ChatApp.Application.Conversations.Queries.GetConversations;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Conversations.Queries.GetConversationById;

public sealed class GetConversationByIdQueryHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<GetConversationByIdQuery, GetConversationByIdResult?>
{
    public async Task<GetConversationByIdResult?> ExecuteAsync(
        GetConversationByIdQuery command,
        CancellationToken cancellationToken)
    {
#pragma warning disable CA1860 // Any() is translated to SQL EXISTS; Count would produce less efficient SQL.
        var isSystemAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            cancellationToken);
        var query = db.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.Id == command.Id);
        if (!isSystemAdmin)
        {
            query = query.Where(conversation => conversation.Participants
                .Any(participant => participant.UserId == command.UserId));
        }

        return await query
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
                    .SingleOrDefault(),
                conversation.CreatedAt,
                conversation.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);
#pragma warning restore CA1860
    }
}

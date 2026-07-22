using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Messages.Realtime;
using ChatApp.Application.Messages.Services;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChatApp.Application.Messages.Commands.SetReaction;

public sealed partial class SetReactionCommandHandler(
    IApplicationDbContext db,
    IConversationAccessService conversationAccess,
    IChatNotifier chatNotifier,
    ILogger<SetReactionCommandHandler> logger)
    : ICommandHandler<SetReactionCommand, ReactionUpdateResult>
{
    public async Task<ReactionUpdateResult> ExecuteAsync(
        SetReactionCommand command,
        CancellationToken cancellationToken)
    {
        var hasAccess = await conversationAccess.IsParticipantAsync(
            command.ConversationId,
            command.UserId,
            cancellationToken);
        if (!hasAccess)
        {
            throw new ResourceNotFoundException("Conversation not found.");
        }

        var messageExists = await db.Messages.AnyAsync(
            message =>
                message.Id == command.MessageId &&
                message.ConversationId == command.ConversationId,
            cancellationToken);
        if (!messageExists)
        {
            throw new ResourceNotFoundException("Message not found.");
        }

        var existing = await db.MessageReactions.SingleOrDefaultAsync(
            reaction =>
                reaction.MessageId == command.MessageId &&
                reaction.UserId == command.UserId &&
                reaction.Emoji == command.Emoji,
            cancellationToken);

        if (command.IsSelected && existing is null)
        {
            db.MessageReactions.Add(
                new MessageReaction(command.MessageId, command.UserId, command.Emoji));
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (!command.IsSelected && existing is not null)
        {
            db.MessageReactions.Remove(existing);
            await db.SaveChangesAsync(cancellationToken);
        }

        var reactions = await db.MessageReactions
            .AsNoTracking()
            .Where(reaction => reaction.MessageId == command.MessageId)
            .OrderBy(reaction => reaction.CreatedAt)
            .Select(reaction => new MessageReactionResult(
                reaction.UserId,
                reaction.User.Username,
                reaction.Emoji))
            .ToArrayAsync(cancellationToken);
        var result = new ReactionUpdateResult(
            command.ConversationId,
            command.MessageId,
            reactions);

        try
        {
            await chatNotifier.ReactionUpdatedAsync(result, cancellationToken);
        }
        catch (Exception exception)
        {
            LogRealtimeNotificationFailed(logger, exception, command.MessageId);
        }

        return result;
    }

    [LoggerMessage(
        EventId = 2101,
        Level = LogLevel.Warning,
        Message = "Reaction update for message {MessageId} was saved but its realtime notification failed")]
    private static partial void LogRealtimeNotificationFailed(
        ILogger logger,
        Exception exception,
        Guid messageId);
}

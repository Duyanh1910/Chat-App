using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Messages.Realtime;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChatApp.Application.Messages.Commands.EditMessage;

public sealed partial class EditMessageCommandHandler(
    IApplicationDbContext db,
    IChatNotifier chatNotifier,
    ILogger<EditMessageCommandHandler> logger)
    : ICommandHandler<EditMessageCommand, EditMessageResult>
{
    public async Task<EditMessageResult> ExecuteAsync(
        EditMessageCommand command,
        CancellationToken cancellationToken)
    {
        var message = await db.Messages
            .Where(candidate =>
                candidate.ConversationId == command.ConversationId &&
                candidate.Id == command.MessageId &&
                candidate.Conversation.Participants.Any(
                    participant => participant.UserId == command.UserId))
            .SingleOrDefaultAsync(cancellationToken);

        if (message is null)
        {
            throw new ResourceNotFoundException("Message not found.");
        }

        if (message.SenderId != command.UserId)
        {
            throw new ForbiddenOperationException("Only the sender can edit this message.");
        }

        message.EditContent(command.Content);

        await db.SaveChangesAsync(cancellationToken);

        var result = new EditMessageResult(
            command.ConversationId,
            command.MessageId,
            command.UserId,
            message.Content,
            message.UpdatedAt);

        try
        {
            await chatNotifier.MessageUpdatedAsync(result, cancellationToken);
        }
        catch (Exception exception)
        {
            LogRealtimeNotificationFailed(logger, exception, message.Id);
        }

        return result;
    }

    [LoggerMessage(
        EventId = 2100,
        Level = LogLevel.Warning,
        Message = "Message {MessageId} was edited but its realtime notification failed")]
    private static partial void LogRealtimeNotificationFailed(
        ILogger logger,
        Exception exception,
        Guid messageId);
}

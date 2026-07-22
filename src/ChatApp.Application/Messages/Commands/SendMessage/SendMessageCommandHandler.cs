using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Messages.Realtime;
using ChatApp.Application.Messages.Services;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChatApp.Application.Messages.Commands.SendMessage;

public sealed partial class SendMessageCommandHandler(
    IApplicationDbContext db,
    IConversationAccessService conversationAccess,
    IFileStorage fileStorage,
    IChatNotifier chatNotifier,
    ILogger<SendMessageCommandHandler> logger)
    : ICommandHandler<SendMessageCommand, MessageResult>
{
    public async Task<MessageResult> ExecuteAsync(
        SendMessageCommand command,
        CancellationToken cancellationToken)
    {
        var isParticipant = await conversationAccess.IsParticipantAsync(
            command.ConversationId,
            command.SenderId,
            cancellationToken);

        if (!isParticipant)
        {
            throw new ResourceNotFoundException("Conversation not found.");
        }

        ReplyPreviewResult? replyTo = null;
        if (command.ReplyToMessageId is not null)
        {
            replyTo = await db.Messages
                .AsNoTracking()
                .Where(candidate =>
                    candidate.Id == command.ReplyToMessageId &&
                    candidate.ConversationId == command.ConversationId)
                .Select(candidate => new ReplyPreviewResult(
                    candidate.Id,
                    new UserSummaryResult(candidate.Sender.Id, candidate.Sender.Username),
                    candidate.Content,
                    candidate.MessageType))
                .SingleOrDefaultAsync(cancellationToken);

            if (replyTo is null)
            {
                throw new ResourceNotFoundException("Reply message not found.");
            }
        }

        var sender = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == command.SenderId)
            .Select(user => new UserSummaryResult(user.Id, user.Username))
            .SingleAsync(cancellationToken);

        var conversation = await db.Conversations
            .SingleAsync(
                candidate => candidate.Id == command.ConversationId,
                cancellationToken);

        var messageType = GetMessageType(command.Attachments);
        var message = new Message(
            command.ConversationId,
            command.SenderId,
            command.Content,
            messageType,
            command.ReplyToMessageId);
        var storedKeys = new List<string>(command.Attachments.Count);
        var attachments = new List<MessageAttachment>(command.Attachments.Count);

        try
        {
            foreach (var upload in command.Attachments)
            {
                var storageKey = await fileStorage.SaveAsync(
                    upload.Content,
                    upload.Extension,
                    cancellationToken);
                storedKeys.Add(storageKey);

                attachments.Add(new MessageAttachment(
                    message.Id,
                    storageKey,
                    Path.GetFileName(upload.FileName),
                    upload.ContentType,
                    upload.FileSize));
            }

            db.Messages.Add(message);
            db.MessageAttachments.AddRange(attachments);
            conversation.MarkActive();
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DeleteStoredFilesAsync(storedKeys);
            throw;
        }

        var result = new MessageResult(
            message.Id,
            message.ConversationId,
            sender,
            message.Content,
            message.MessageType,
            replyTo,
            attachments
                .Select(attachment => new MessageAttachmentResult(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.FileSize))
                .ToArray(),
            [],
            message.CreatedAt,
            message.UpdatedAt);

        try
        {
            await chatNotifier.MessageSentAsync(result, cancellationToken);
        }
        catch (Exception exception)
        {
            LogRealtimeNotificationFailed(logger, exception, message.Id);
        }

        return result;
    }

    private static MessageType GetMessageType(
        IReadOnlyCollection<MessageAttachmentUpload> attachments)
    {
        if (attachments.Count == 0)
        {
            return MessageType.Text;
        }

        return attachments.All(attachment =>
            attachment.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                ? MessageType.Image
                : MessageType.File;
    }

    private async Task DeleteStoredFilesAsync(IEnumerable<string> storageKeys)
    {
        foreach (var storageKey in storageKeys)
        {
            try
            {
                await fileStorage.DeleteAsync(storageKey, CancellationToken.None);
            }
            catch (Exception exception)
            {
                LogStoredFileCleanupFailed(logger, exception, storageKey);
            }
        }
    }

    [LoggerMessage(
        EventId = 2102,
        Level = LogLevel.Warning,
        Message = "Message {MessageId} was saved but its realtime notification failed")]
    private static partial void LogRealtimeNotificationFailed(
        ILogger logger,
        Exception exception,
        Guid messageId);

    [LoggerMessage(
        EventId = 2103,
        Level = LogLevel.Error,
        Message = "Failed to clean up stored file {StorageKey}")]
    private static partial void LogStoredFileCleanupFailed(
        ILogger logger,
        Exception exception,
        string storageKey);
}

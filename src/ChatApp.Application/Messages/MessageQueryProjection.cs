using System.Linq.Expressions;
using ChatApp.Domain.Entities;

namespace ChatApp.Application.Messages;

public static class MessageQueryProjection
{
    public static Expression<Func<Message, MessageResult>> ToResult()
    {
        return message => new MessageResult(
            message.Id,
            message.ConversationId,
            new UserSummaryResult(message.Sender.Id, message.Sender.Username),
            message.Content,
            message.MessageType,
            message.ReplyToMessage == null
                ? null
                : new ReplyPreviewResult(
                    message.ReplyToMessage.Id,
                    new UserSummaryResult(
                        message.ReplyToMessage.Sender.Id,
                        message.ReplyToMessage.Sender.Username),
                    message.ReplyToMessage.Content,
                    message.ReplyToMessage.MessageType),
            message.Attachments
                .OrderBy(attachment => attachment.CreatedAt)
                .Select(attachment => new MessageAttachmentResult(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.FileSize))
                .ToArray(),
            message.Reactions
                .OrderBy(reaction => reaction.CreatedAt)
                .Select(reaction => new MessageReactionResult(
                    reaction.UserId,
                    reaction.User.Username,
                    reaction.Emoji))
                .ToArray(),
            message.CreatedAt,
            message.UpdatedAt);
    }
}

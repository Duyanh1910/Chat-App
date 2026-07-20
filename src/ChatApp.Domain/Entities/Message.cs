using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class Message : BaseEntity
{
    public const int ContentMaxLength = 4_000;

    private Message()
    {
    }

    public Message(
        Guid conversationId,
        Guid senderId,
        string? content,
        MessageType messageType,
        Guid? replyToMessageId = null)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        MessageType = messageType;
        Content = NormalizeContent(content);
        ReplyToMessageId = replyToMessageId;
    }

    public Guid ConversationId { get; private set; }

    public Guid SenderId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public MessageType MessageType { get; private set; }

    public Guid? ReplyToMessageId { get; private set; }

    public Conversation Conversation { get; private set; } = null!;

    public User Sender { get; private set; } = null!;

    public Message? ReplyToMessage { get; private set; }

    public ICollection<Message> Replies { get; private set; } = new List<Message>();

    public ICollection<MessageAttachment> Attachments { get; private set; } = new List<MessageAttachment>();

    public ICollection<MessageReaction> Reactions { get; private set; } = new List<MessageReaction>();

    public void EditContent(string content)
    {
        Content = NormalizeContent(content);
        MarkUpdated();
    }

    private static string NormalizeContent(string? content)
    {
        return content?.Trim() ?? string.Empty;
    }
}

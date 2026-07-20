using ChatApp.Domain.Enums;

namespace ChatApp.Domain.Entities;

public sealed class ConversationParticipant
{
    private ConversationParticipant()
    {
    }

    public ConversationParticipant(Guid conversationId, Guid userId, ConversationRole role)
    {
        ConversationId = conversationId;
        UserId = userId;
        ChangeRole(role);
        JoinedAt = DateTimeOffset.UtcNow;
    }

    public Guid ConversationId { get; private set; }

    public Guid UserId { get; private set; }

    public ConversationRole Role { get; private set; }
    public Guid? LastReadMessageId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public Conversation Conversation { get; private set; } = null!;

    public User User { get; private set; } = null!;

    public Message? LastReadMessage { get; private set; }

    public void MarkAsRead(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (message.ConversationId != ConversationId)
        {
            throw new InvalidOperationException(
                "The last-read message must belong to the participant's conversation.");
        }

        LastReadMessageId = message.Id;
        LastReadMessage = message;
    }

    public void ClearLastReadMessage()
    {
        LastReadMessageId = null;
        LastReadMessage = null;
    }

    public void ChangeRole(ConversationRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "The conversation role is invalid.");
        }

        Role = role;
    }
}

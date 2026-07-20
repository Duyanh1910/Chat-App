using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class MessageReaction : BaseEntity
{
    public const int EmojiMaxLength = 16;

    public static readonly IReadOnlySet<string> SupportedEmojis = new HashSet<string>(StringComparer.Ordinal)
    {
        "👍",
        "❤️",
        "😂",
        "😮",
        "😢",
        "🎉"
    };

    private MessageReaction()
    {
    }

    public MessageReaction(Guid messageId, Guid userId, string emoji)
    {
        if (!SupportedEmojis.Contains(emoji))
        {
            throw new ArgumentOutOfRangeException(nameof(emoji), "Emoji is not supported.");
        }

        MessageId = messageId;
        UserId = userId;
        Emoji = emoji;
    }

    public Guid MessageId { get; private set; }

    public Guid UserId { get; private set; }

    public string Emoji { get; private set; } = string.Empty;

    public Message Message { get; private set; } = null!;

    public User User { get; private set; } = null!;
}

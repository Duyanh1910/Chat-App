using ChatApp.Domain.Entities;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class MessageReactionTests
{
    [Fact]
    public void Constructor_WithSupportedEmoji_CreatesReaction()
    {
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var reaction = new MessageReaction(messageId, userId, "👍");

        Assert.Equal(messageId, reaction.MessageId);
        Assert.Equal(userId, reaction.UserId);
        Assert.Equal("👍", reaction.Emoji);
    }

    [Fact]
    public void Constructor_WithUnsupportedEmoji_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MessageReaction(Guid.NewGuid(), Guid.NewGuid(), "🚀"));
    }
}

using ChatApp.Application.Messages.Queries.GetMessages;
using ChatApp.WebApi.Endpoints.Messages.GetList;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class MessageCursorCodecTests
{
    [Fact]
    public void EncodeThenDecode_PreservesTimestampAndId()
    {
        var expected = new MessagePageCursor(
            new DateTimeOffset(2026, 7, 17, 12, 30, 0, TimeSpan.Zero).AddTicks(1230),
            Guid.NewGuid());

        var encoded = MessageCursorCodec.Encode(expected);
        var valid = MessageCursorCodec.TryDecode(encoded, out var actual);

        Assert.True(valid);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("not-base64")]
    [InlineData("YWJj")]
    public void TryDecode_WithInvalidCursor_ReturnsFalse(string cursor)
    {
        Assert.False(MessageCursorCodec.TryDecode(cursor, out _));
    }
}

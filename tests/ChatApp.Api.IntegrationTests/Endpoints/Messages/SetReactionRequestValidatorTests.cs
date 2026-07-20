using ChatApp.WebApi.Endpoints.Messages.Reactions;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class SetReactionRequestValidatorTests
{
    private readonly SetReactionRequestValidator _validator = new();

    [Fact]
    public void Validate_WithSupportedEmoji_IsValid()
    {
        var result = _validator.Validate(new SetReactionRequest
        {
            ConversationId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Emoji = "❤️"
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithUnsupportedEmoji_IsInvalid()
    {
        var result = _validator.Validate(new SetReactionRequest
        {
            ConversationId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Emoji = "🚀"
        });

        Assert.False(result.IsValid);
    }
}

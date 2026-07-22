using ChatApp.Domain.Entities;
using ChatApp.WebApi.Endpoints.Messages.EditMessage;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class EditMessageRequestValidatorTests
{
    private readonly EditMessageRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        var request = new EditMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Content = "Updated content"
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyRouteIds_IsInvalid()
    {
        var request = new EditMessageRequest
        {
            Content = "Updated content"
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_WhitespaceContent_IsInvalid()
    {
        var request = new EditMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Content = "   "
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_ContentOverDomainLimit_IsInvalid()
    {
        var request = new EditMessageRequest
        {
            ConversationId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Content = new string('a', Message.ContentMaxLength + 1)
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}

using ChatApp.WebApi.Endpoints.Conversations.GetConversationAttachments;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class GetConversationAttachmentsRequestValidatorTests
{
    private readonly GetConversationAttachmentsRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        var request = new GetConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            Limit = 24,
            Offset = 0
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyConversationId_IsInvalid()
    {
        var result = _validator.Validate(new GetConversationAttachmentsRequest());

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_LimitOutsideAllowedRange_IsInvalid(int limit)
    {
        var request = new GetConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            Limit = limit
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_NegativeOffset_IsInvalid()
    {
        var request = new GetConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            Offset = -1
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}

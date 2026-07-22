using ChatApp.WebApi.Endpoints.Conversations.Attachments.Index;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class IndexConversationAttachmentsRequestValidatorTests
{
    private readonly IndexConversationAttachmentsRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_IsValid()
    {
        var request = new IndexConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            Page = 1,
            PerPage = 24
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyConversationId_IsInvalid()
    {
        var result = _validator.Validate(new IndexConversationAttachmentsRequest());

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_PerPageOutsideAllowedRange_IsInvalid(int perPage)
    {
        var request = new IndexConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            PerPage = perPage
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_PageBelowOne_IsInvalid()
    {
        var request = new IndexConversationAttachmentsRequest
        {
            ConversationId = Guid.NewGuid(),
            Page = 0
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}

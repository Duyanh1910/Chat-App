using ChatApp.WebApi.Endpoints.Conversations.Show;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class ConversationQueryRequestValidatorTests
{
    [Fact]
    public void Validate_ShowWithEmptyConversationId_IsInvalid()
    {
        var validator = new ShowConversationRequestValidator();

        var result = validator.Validate(new ShowConversationRequest());

        Assert.False(result.IsValid);
    }
}

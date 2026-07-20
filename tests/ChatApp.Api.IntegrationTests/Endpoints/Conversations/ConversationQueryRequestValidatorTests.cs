using ChatApp.WebApi.Endpoints.Conversations.GetById;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class ConversationQueryRequestValidatorTests
{
    [Fact]
    public void Validate_GetByIdWithEmptyConversationId_IsInvalid()
    {
        var validator = new GetConversationByIdRequestValidator();

        var result = validator.Validate(new GetConversationByIdRequest());

        Assert.False(result.IsValid);
    }
}

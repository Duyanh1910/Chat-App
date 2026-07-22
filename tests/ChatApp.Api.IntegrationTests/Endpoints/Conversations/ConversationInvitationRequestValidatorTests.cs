using ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Store;
using ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Join;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class ConversationInvitationRequestValidatorTests
{
    [Fact]
    public void CreateLink_WithFutureExpiryAndPositiveMaxUses_IsValid()
    {
        var request = new StoreConversationInvitationRequest
        {
            ConversationId = Guid.NewGuid(),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            MaxUses = 5
        };

        var result = new StoreConversationInvitationRequestValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateLink_WithPastExpiryAndNonPositiveMaxUses_IsInvalid()
    {
        var request = new StoreConversationInvitationRequest
        {
            ConversationId = Guid.NewGuid(),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            MaxUses = 0
        };

        var result = new StoreConversationInvitationRequestValidator().Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationInvitationRequest.ExpiresAt));
        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationInvitationRequest.MaxUses));
    }

    [Fact]
    public void JoinLink_WithEmptyToken_IsInvalid()
    {
        var result = new JoinInvitationLinkRequestValidator().Validate(
            new JoinInvitationLinkRequest());

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(JoinInvitationLinkRequest.Token));
    }
}

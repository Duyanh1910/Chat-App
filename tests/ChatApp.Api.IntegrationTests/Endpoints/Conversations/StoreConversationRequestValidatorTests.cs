using ChatApp.Domain.Entities;
using ChatApp.WebApi.Endpoints.Conversations.Store;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class StoreConversationRequestValidatorTests
{
    private static readonly Guid ParticipantId = Guid.NewGuid();
    private readonly StoreConversationRequestValidator _validator = new();

    [Fact]
    public void Validate_DirectConversationWithOneParticipant_IsValid()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Direct,
            ParticipantIds = [ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_GroupConversationWithoutName_IsInvalid()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Group,
            ParticipantIds = [ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationRequest.Name));
    }

    [Fact]
    public void Validate_GroupConversationWithOneParticipant_IsInvalid()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = [ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_GroupConversationWithTwoParticipants_IsValid()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = [ParticipantId, Guid.NewGuid()]
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_DuplicateParticipantIds_IsInvalid()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = [ParticipantId, ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationRequest.ParticipantIds));
    }

    [Fact]
    public void Validate_NullParticipantIds_IsInvalidWithoutThrowing()
    {
        var request = new StoreConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = null!
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationRequest.ParticipantIds));
    }
}

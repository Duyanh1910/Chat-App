using ChatApp.Domain.Entities;
using ChatApp.WebApi.Endpoints.Conversations.Create;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class CreateConversationRequestValidatorTests
{
    private static readonly Guid ParticipantId = Guid.NewGuid();
    private readonly CreateConversationRequestValidator _validator = new();

    [Fact]
    public void Validate_DirectConversationWithOneParticipant_IsValid()
    {
        var request = new CreateConversationRequest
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
        var request = new CreateConversationRequest
        {
            Type = ConversationType.Group,
            ParticipantIds = [ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(CreateConversationRequest.Name));
    }

    [Fact]
    public void Validate_GroupConversationWithOneParticipant_IsInvalid()
    {
        var request = new CreateConversationRequest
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
        var request = new CreateConversationRequest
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
        var request = new CreateConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = [ParticipantId, ParticipantId]
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(CreateConversationRequest.ParticipantIds));
    }

    [Fact]
    public void Validate_NullParticipantIds_IsInvalidWithoutThrowing()
    {
        var request = new CreateConversationRequest
        {
            Type = ConversationType.Group,
            Name = "Team",
            ParticipantIds = null!
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(CreateConversationRequest.ParticipantIds));
    }
}

using ChatApp.Domain.Enums;
using ChatApp.WebApi.Endpoints.Conversations.TransferConversationRole;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class TransferConversationRoleRequestValidatorTests
{
    private readonly TransferConversationRoleRequestValidator _validator = new();

    [Fact]
    public void Validate_WithRouteIdsAndDefinedRole_IsValid()
    {
        var request = new TransferConversationRoleRequest
        {
            ConversationId = Guid.NewGuid(),
            TargetUserId = Guid.NewGuid(),
            Role = ConversationRole.Admin
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithEmptyConversationId_IsInvalid()
    {
        var request = new TransferConversationRoleRequest
        {
            TargetUserId = Guid.NewGuid(),
            Role = ConversationRole.Member
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(TransferConversationRoleRequest.ConversationId));
    }

    [Fact]
    public void Validate_WithEmptyTargetUserId_IsInvalid()
    {
        var request = new TransferConversationRoleRequest
        {
            ConversationId = Guid.NewGuid(),
            Role = ConversationRole.Member
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(TransferConversationRoleRequest.TargetUserId));
    }

    [Fact]
    public void Validate_WithUndefinedRole_IsInvalid()
    {
        var request = new TransferConversationRoleRequest
        {
            ConversationId = Guid.NewGuid(),
            TargetUserId = Guid.NewGuid(),
            Role = (ConversationRole)999
        };

        var result = _validator.Validate(request);

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(TransferConversationRoleRequest.Role));
    }
}

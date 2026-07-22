using ChatApp.Domain.Entities;
using ChatApp.WebApi.Endpoints.Conversations.Destroy;
using ChatApp.WebApi.Endpoints.Conversations.LeaveConversation;
using ChatApp.WebApi.Endpoints.Conversations.MarkRead;
using ChatApp.WebApi.Endpoints.Conversations.Participants.Destroy;
using ChatApp.WebApi.Endpoints.Conversations.Participants.Store;
using ChatApp.WebApi.Endpoints.Conversations.RenameConversation;

namespace ChatApp.Api.IntegrationTests.Endpoints.Conversations;

public sealed class ConversationMutationRequestValidatorTests
{
    [Fact]
    public void AddMember_WithConversationAndUserIds_IsValid()
    {
        var result = new StoreConversationParticipantRequestValidator().Validate(
            new StoreConversationParticipantRequest
            {
                ConversationId = Guid.NewGuid(),
                UserId = Guid.NewGuid()
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void AddMember_WithEmptyUserId_IsInvalid()
    {
        var result = new StoreConversationParticipantRequestValidator().Validate(
            new StoreConversationParticipantRequest
            {
                ConversationId = Guid.NewGuid()
            });

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(StoreConversationParticipantRequest.UserId));
    }

    [Fact]
    public void Rename_WithValidName_IsValid()
    {
        var result = new RenameConversationRequestValidator().Validate(
            new RenameConversationRequest
            {
                ConversationId = Guid.NewGuid(),
                Name = "Engineering"
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rename_WithTooLongName_IsInvalid()
    {
        var result = new RenameConversationRequestValidator().Validate(
            new RenameConversationRequest
            {
                ConversationId = Guid.NewGuid(),
                Name = new string('a', Conversation.NameMaxLength + 1)
            });

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(RenameConversationRequest.Name));
    }

    [Fact]
    public void KickMember_WithRouteIds_IsValid()
    {
        var result = new DestroyConversationParticipantRequestValidator().Validate(
            new DestroyConversationParticipantRequest
            {
                ConversationId = Guid.NewGuid(),
                TargetUserId = Guid.NewGuid()
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void KickMember_WithEmptyTargetId_IsInvalid()
    {
        var result = new DestroyConversationParticipantRequestValidator().Validate(
            new DestroyConversationParticipantRequest
            {
                ConversationId = Guid.NewGuid()
            });

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(DestroyConversationParticipantRequest.TargetUserId));
    }

    [Fact]
    public void Leave_WithNoOwnershipTransfer_IsValid()
    {
        var result = new LeaveConversationRequestValidator().Validate(
            new LeaveConversationRequest
            {
                ConversationId = Guid.NewGuid()
            });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Leave_WithEmptyOwnershipTransferId_IsInvalid()
    {
        var result = new LeaveConversationRequestValidator().Validate(
            new LeaveConversationRequest
            {
                ConversationId = Guid.NewGuid(),
                TransferOwnershipToUserId = Guid.Empty
            });

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(LeaveConversationRequest.TransferOwnershipToUserId));
    }

    [Fact]
    public void MarkRead_WithEmptyConversationId_IsInvalid()
    {
        var result = new MarkConversationReadRequestValidator().Validate(
            new MarkConversationReadRequest());

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(MarkConversationReadRequest.ConversationId));
    }

    [Fact]
    public void Destroy_WithEmptyConversationId_IsInvalid()
    {
        var result = new DestroyConversationRequestValidator().Validate(
            new DestroyConversationRequest());

        Assert.Contains(
            result.Errors,
            failure => failure.PropertyName == nameof(DestroyConversationRequest.ConversationId));
    }
}

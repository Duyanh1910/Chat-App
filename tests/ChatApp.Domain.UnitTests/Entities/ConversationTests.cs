using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class ConversationTests
{
    [Fact]
    public void AddParticipant_WhenUserAlreadyExists_Throws()
    {
        var userId = Guid.NewGuid();
        var conversation = new Conversation(ConversationType.Group, userId, "Team");
        conversation.AddParticipant(userId, ConversationRole.Owner);

        Assert.Throws<InvalidOperationException>(() =>
            conversation.AddParticipant(userId));
    }

    [Fact]
    public void AddParticipant_WhenDirectConversationAlreadyHasTwoParticipants_Throws()
    {
        var conversation = new Conversation(
            ConversationType.Direct,
            Guid.NewGuid());
        conversation.AddParticipant(Guid.NewGuid());
        conversation.AddParticipant(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            conversation.AddParticipant(Guid.NewGuid()));
    }

    [Fact]
    public void ChangeParticipantRole_WhenTransferringOwnership_DemotesCurrentOwner()
    {
        var ownerId = Guid.NewGuid();
        var successorId = Guid.NewGuid();
        var conversation = new Conversation(ConversationType.Group, ownerId, "Team");
        var owner = conversation.AddParticipant(ownerId, ConversationRole.Owner);
        var successor = conversation.AddParticipant(successorId);

        var previousRole = conversation.ChangeParticipantRole(
            successorId,
            ConversationRole.Owner);

        Assert.Equal(ConversationRole.Member, previousRole);
        Assert.Equal(ConversationRole.Admin, owner.Role);
        Assert.Equal(ConversationRole.Owner, successor.Role);
    }

    [Fact]
    public void ChangeParticipantRole_WhenDemotingCurrentOwner_Throws()
    {
        var ownerId = Guid.NewGuid();
        var conversation = new Conversation(ConversationType.Group, ownerId, "Team");
        conversation.AddParticipant(ownerId, ConversationRole.Owner);

        Assert.Throws<InvalidOperationException>(() =>
            conversation.ChangeParticipantRole(ownerId, ConversationRole.Member));
    }
}

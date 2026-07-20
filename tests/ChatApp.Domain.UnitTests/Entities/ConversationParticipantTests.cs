using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class ConversationParticipantTests
{
    [Fact]
    public void ChangeRole_WithDefinedRole_UpdatesRole()
    {
        var participant = new ConversationParticipant(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ConversationRole.Member);

        participant.ChangeRole(ConversationRole.Admin);

        Assert.Equal(ConversationRole.Admin, participant.Role);
    }

    [Fact]
    public void ChangeRole_WithUndefinedRole_Throws()
    {
        var participant = new ConversationParticipant(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ConversationRole.Member);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            participant.ChangeRole((ConversationRole)999));
    }

    [Fact]
    public void Constructor_WithUndefinedRole_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConversationParticipant(
                Guid.NewGuid(),
                Guid.NewGuid(),
                (ConversationRole)999));
    }
}

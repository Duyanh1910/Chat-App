using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class ConversationInvitationTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 21, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_WithValidValues_CreatesOpenInvitation()
    {
        var invitation = CreateInvitation(maxUses: 2);

        Assert.Equal(InvitationStatus.Open, invitation.Status);
        Assert.Equal("hashed-token", invitation.Token);
        Assert.Equal(2, invitation.MaxUses);
        Assert.Equal(0, invitation.UsesCount);
        Assert.True(invitation.CanUse(Now));
    }

    [Fact]
    public void MarkUsed_WhenMaximumUsesIsReached_MakesInvitationUnavailable()
    {
        var invitation = CreateInvitation(maxUses: 1);

        invitation.MarkUsed(Now);

        Assert.Equal(1, invitation.UsesCount);
        Assert.False(invitation.CanUse(Now));
        Assert.Throws<InvalidOperationException>(() => invitation.MarkUsed(Now));
    }

    [Fact]
    public void Cancel_OpenInvitation_PreventsFurtherUse()
    {
        var invitation = CreateInvitation();

        invitation.Cancel();

        Assert.Equal(InvitationStatus.Cancelled, invitation.Status);
        Assert.False(invitation.CanUse(Now));
    }

    [Fact]
    public void MarkExpired_AfterExpiry_ChangesStatusToExpired()
    {
        var invitation = CreateInvitation(expiresAt: Now.AddMinutes(1));

        invitation.MarkExpired(Now.AddMinutes(1));

        Assert.Equal(InvitationStatus.Expired, invitation.Status);
        Assert.False(invitation.CanUse(Now.AddMinutes(1)));
    }

    private static ConversationInvitation CreateInvitation(
        DateTimeOffset? expiresAt = null,
        int? maxUses = null)
    {
        return new ConversationInvitation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "hashed-token",
            expiresAt ?? Now.AddDays(1),
            maxUses);
    }
}

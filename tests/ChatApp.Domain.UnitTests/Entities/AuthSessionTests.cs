using ChatApp.Domain.Entities;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class AuthSessionTests
{
    [Fact]
    public void Revoke_ActiveSession_SetsRevokedAt()
    {
        var session = new AuthSession(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddHours(1));

        session.Revoke();

        Assert.NotNull(session.RevokedAt);
    }

    [Fact]
    public void Revoke_AlreadyRevokedSession_DoesNotChangeRevokedAt()
    {
        var session = new AuthSession(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddHours(1));
        session.Revoke();
        var revokedAt = session.RevokedAt;

        session.Revoke();

        Assert.Equal(revokedAt, session.RevokedAt);
    }
}

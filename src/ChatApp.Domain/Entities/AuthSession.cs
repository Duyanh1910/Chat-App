using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class AuthSession : BaseEntity
{
    private AuthSession()
    {
    }

    public AuthSession(Guid userId, DateTimeOffset expiresAt)
    {
        UserId = userId;
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public User User { get; private set; } = null!;

    public void Revoke()
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = DateTimeOffset.UtcNow;
        MarkUpdated();
    }
}

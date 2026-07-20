using ChatApp.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Authentication.Services;

public sealed class AuthSessionValidator(IApplicationDbContext db) : IAuthSessionValidator
{
    public Task<bool> IsActiveAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        return db.AuthSessions
            .AsNoTracking()
            .AnyAsync(
                session =>
                    session.Id == sessionId &&
                    session.UserId == userId &&
                    session.RevokedAt == null &&
                    session.ExpiresAt > now,
                cancellationToken);
    }
}

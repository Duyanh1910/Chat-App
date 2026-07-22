using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Authentication.Queries.GetCurrentSession;

public sealed class GetCurrentSessionQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetCurrentSessionQuery, GetCurrentSessionResult?>
{
    public Task<GetCurrentSessionResult?> ExecuteAsync(
        GetCurrentSessionQuery command,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return db.AuthSessions
            .AsNoTracking()
            .Where(session =>
                session.Id == command.SessionId &&
                session.UserId == command.UserId &&
                session.RevokedAt == null &&
                session.ExpiresAt > now)
            .Select(session => new GetCurrentSessionResult(
                session.User.Id,
                session.User.Username,
                session.User.Email,
                session.User.UserRoles
                    .OrderBy(userRole => userRole.Role.Name)
                    .Select(userRole => userRole.Role.Name)
                    .ToArray(),
                session.ExpiresAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

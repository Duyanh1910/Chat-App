using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Authentication.Commands.Logout;

public sealed class LogoutCommandHandler(IApplicationDbContext db)
    : ICommandHandler<LogoutCommand, bool>
{
    public async Task<bool> ExecuteAsync(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var session = await db.AuthSessions
            .SingleOrDefaultAsync(
                candidate => candidate.Id == command.SessionId,
                cancellationToken);

        if (session is null)
        {
            return false;
        }

        session.Revoke();
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}

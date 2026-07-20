using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Authentication.Commands.Login;

public sealed class LoginCommandHandler(
    IApplicationDbContext db,
    IPasswordVerifier passwordVerifier)
    : ICommandHandler<LoginCommand, LoginResult?>
{
    public async Task<LoginResult?> ExecuteAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .SingleOrDefaultAsync(
                candidate => candidate.Email == normalizedEmail,
                cancellationToken);

        if (user is null || !passwordVerifier.Verify(user, command.Password))
        {
            return null;
        }

        var session = new AuthSession(user.Id, command.SessionExpiresAt);
        db.AuthSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);

        return new LoginResult(
            session.Id,
            user.Id,
            user.Username,
            user.Email,
            session.ExpiresAt);
    }
}

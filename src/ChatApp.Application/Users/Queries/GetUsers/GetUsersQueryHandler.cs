using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetUsersQuery, GetUsersResult>
{
    public async Task<GetUsersResult> ExecuteAsync(
        GetUsersQuery command,
        CancellationToken cancellationToken)
    {
        var query = db.Users
            .AsNoTracking()
            .Where(user => user.Id != command.CurrentUserId);

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var normalizedSearch = command.Search.Trim().ToLowerInvariant();
            query = query.Where(user =>
                user.Username.ToLower().Contains(normalizedSearch) ||
                user.Email.Contains(normalizedSearch));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(user => user.Username)
            .ThenBy(user => user.Id)
            .Skip((command.Page - 1) * command.PageSize)
            .Take(command.PageSize)
            .Select(user => new UserListItemResult(
                user.Id,
                user.Username,
                user.Email))
            .ToArrayAsync(cancellationToken);

        return new GetUsersResult(items, command.Page, command.PageSize, total);
    }
}

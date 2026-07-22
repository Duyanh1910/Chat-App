using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Pagination;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetUsersQuery, PaginatedResult<UserListItemResult>>
{
    public async Task<PaginatedResult<UserListItemResult>> ExecuteAsync(
        GetUsersQuery command,
        CancellationToken cancellationToken)
    {
        var query = db.Users
            .AsNoTracking()
            .Where(user => user.Id != command.CurrentUserId);

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var normalizedSearch = command.Search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // These overloads are translated by EF Core; culture/StringComparison overloads are not SQL-translatable.
            query = query.Where(user =>
                user.Username.ToLower().Contains(normalizedSearch) ||
                user.Email.ToLower().Contains(normalizedSearch));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(user => user.Username)
            .ThenBy(user => user.Id)
            .Skip((command.Page - 1) * command.PerPage)
            .Take(command.PerPage)
            .Select(user => new UserListItemResult(
                user.Id,
                user.Username,
                user.Email))
            .ToArrayAsync(cancellationToken);

        return new PaginatedResult<UserListItemResult>(
            items,
            command.Page,
            command.PerPage,
            total);
    }
}

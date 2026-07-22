using ChatApp.Application.Common.Pagination;
using FastEndpoints;

namespace ChatApp.Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery(
    Guid CurrentUserId,
    string? Search,
    int Page,
    int PerPage)
    : ICommand<PaginatedResult<UserListItemResult>>;

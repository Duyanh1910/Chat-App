namespace ChatApp.Application.Users.Queries.GetUsers;

public sealed record GetUsersResult(
    IReadOnlyCollection<UserListItemResult> Items,
    int Page,
    int PageSize,
    int Total);

public sealed record UserListItemResult(
    Guid Id,
    string Username,
    string Email);

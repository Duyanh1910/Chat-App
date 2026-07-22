namespace ChatApp.Application.Users.Queries.GetUsers;

public sealed record UserListItemResult(
    Guid Id,
    string Username,
    string Email);

namespace ChatApp.Application.Authentication.Commands.Login;

public sealed record LoginResult(
    Guid SessionId,
    Guid UserId,
    string Username,
    string Email,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset ExpiresAt);

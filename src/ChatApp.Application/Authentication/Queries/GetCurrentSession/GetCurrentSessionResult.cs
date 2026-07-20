namespace ChatApp.Application.Authentication.Queries.GetCurrentSession;

public sealed record GetCurrentSessionResult(
    Guid UserId,
    string Username,
    string Email,
    DateTimeOffset ExpiresAt);

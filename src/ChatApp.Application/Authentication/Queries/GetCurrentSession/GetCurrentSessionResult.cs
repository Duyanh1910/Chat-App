namespace ChatApp.Application.Authentication.Queries.GetCurrentSession;

public sealed record GetCurrentSessionResult(
    Guid UserId,
    string Username,
    string Email,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset ExpiresAt);

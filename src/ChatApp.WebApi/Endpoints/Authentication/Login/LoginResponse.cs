namespace ChatApp.WebApi.Endpoints.Authentication.Login;

/// <summary>Authenticated user information, system roles, and session expiry.</summary>
public sealed record LoginResponse(
    Guid UserId,
    string Username,
    string Email,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset ExpiresAt);

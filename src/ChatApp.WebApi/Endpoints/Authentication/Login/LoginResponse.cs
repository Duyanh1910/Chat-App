namespace ChatApp.WebApi.Endpoints.Authentication.Login;

/// <summary>Authenticated user information and session expiry.</summary>
public sealed record LoginResponse(
    Guid UserId,
    string Username,
    string Email,
    DateTimeOffset ExpiresAt);

namespace ChatApp.WebApi.Endpoints.Authentication.Login;

/// <summary>Credentials used to start an authenticated session.</summary>
public sealed record LoginRequest
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public bool RememberMe { get; init; }
}

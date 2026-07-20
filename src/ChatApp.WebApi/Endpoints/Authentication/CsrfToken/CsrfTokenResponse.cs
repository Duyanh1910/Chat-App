namespace ChatApp.WebApi.Endpoints.Authentication.CsrfToken;

/// <summary>Anti-forgery token required by cookie-authenticated multipart requests.</summary>
public sealed record CsrfTokenResponse(string RequestToken);

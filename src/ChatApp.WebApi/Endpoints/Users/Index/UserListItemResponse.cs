namespace ChatApp.WebApi.Endpoints.Users.Index;

/// <summary>A user available for starting a conversation.</summary>
public sealed record UserListItemResponse(
    Guid Id,
    string Username,
    string Email);

namespace ChatApp.WebApi.Endpoints.Users.GetList;

/// <summary>A user available for starting a conversation.</summary>
public sealed record UserListItemResponse(
    Guid Id,
    string Username,
    string Email);

/// <summary>A page of users available for starting a conversation.</summary>
public sealed record UserListResponse(
    IReadOnlyCollection<UserListItemResponse> Items,
    int Page,
    int PageSize,
    int Total);

namespace ChatApp.WebApi.Endpoints.Users.GetList;

/// <summary>Search and pagination values for the user directory.</summary>
public sealed record GetUsersRequest
{
    public string? Search { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}

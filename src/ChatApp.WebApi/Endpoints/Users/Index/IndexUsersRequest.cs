using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Users.Index;

/// <summary>Search and pagination values for the user directory.</summary>
public sealed record IndexUsersRequest : IPaginationRequest
{
    public string? Search { get; init; }

    public int Page { get; init; } = PaginationDefaults.Page;

    [BindFrom("per_page")]
    public int PerPage { get; init; } = PaginationDefaults.PerPage;
}

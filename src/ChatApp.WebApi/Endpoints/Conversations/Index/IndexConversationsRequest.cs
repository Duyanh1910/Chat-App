using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Index;

/// <summary>Pagination values for retrieving conversations.</summary>
public sealed record IndexConversationsRequest : IPaginationRequest
{
    public int Page { get; init; } = PaginationDefaults.Page;

    [BindFrom("per_page")]
    public int PerPage { get; init; } = PaginationDefaults.PerPage;
}

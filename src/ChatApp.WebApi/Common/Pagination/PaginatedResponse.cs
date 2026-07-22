using System.Text.Json.Serialization;

namespace ChatApp.WebApi.Common.Pagination;

/// <summary>Represents a page of API resources.</summary>
public sealed record PaginatedResponse<T>(
    IReadOnlyCollection<T> Items,
    int Page,
    [property: JsonPropertyName("per_page")] int PerPage,
    int Total,
    [property: JsonPropertyName("has_next")] bool HasNext);

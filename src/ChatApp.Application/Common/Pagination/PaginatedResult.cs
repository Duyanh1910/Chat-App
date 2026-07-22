namespace ChatApp.Application.Common.Pagination;

/// <summary>Represents one page of application query results.</summary>
public sealed record PaginatedResult<T>(
    IReadOnlyCollection<T> Items,
    int Page,
    int PerPage,
    int Total)
{
    public bool HasNext => (long)Page * PerPage < Total;
}

namespace ChatApp.WebApi.Common.Pagination;

public interface IPaginationRequest
{
    int Page { get; }

    int PerPage { get; }
}

using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Users.Index;

public sealed class IndexUsersRequestValidator : Validator<IndexUsersRequest>
{
    public IndexUsersRequestValidator()
    {
        RuleFor(request => request.Search).MaximumLength(100);
        this.AddPaginationRules();
    }
}

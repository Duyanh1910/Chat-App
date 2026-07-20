using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Users.GetList;

public sealed class GetUsersRequestValidator : Validator<GetUsersRequest>
{
    public GetUsersRequestValidator()
    {
        RuleFor(request => request.Search).MaximumLength(100);
        RuleFor(request => request.Page).GreaterThanOrEqualTo(1);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 50);
    }
}

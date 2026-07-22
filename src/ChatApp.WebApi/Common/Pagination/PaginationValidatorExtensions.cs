using FluentValidation;

namespace ChatApp.WebApi.Common.Pagination;

public static class PaginationValidatorExtensions
{
    public static void AddPaginationRules<TRequest>(this AbstractValidator<TRequest> validator)
        where TRequest : IPaginationRequest
    {
        validator.RuleFor(request => request.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1");

        validator.RuleFor(request => request.PerPage)
            .InclusiveBetween(1, PaginationDefaults.MaxPerPage)
            .WithMessage($"PerPage must be between 1 and {PaginationDefaults.MaxPerPage}");
    }
}

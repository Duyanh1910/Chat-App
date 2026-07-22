using ChatApp.Application.Users.Queries.GetUsers;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Users.Index;

public sealed class IndexUsersEndpoint
    : Endpoint<IndexUsersRequest, PaginatedResponse<UserListItemResponse>>
{
    public override void Configure()
    {
        Get("/");
        Group<UsersGroup>();
        Summary(summary =>
        {
            summary.Summary = "List users";
            summary.Description = "Returns a searchable page of users excluding the authenticated user.";
            summary.Response<PaginatedResponse<UserListItemResponse>>(
                StatusCodes.Status200OK,
                "Users returned.");
        });
    }

    public override async Task HandleAsync(
        IndexUsersRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetUsersQuery(
                userId,
                request.Search,
                request.Page,
                request.PerPage)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new PaginatedResponse<UserListItemResponse>(
                result.Items
                    .Select(user => new UserListItemResponse(user.Id, user.Username, user.Email))
                    .ToArray(),
                result.Page,
                result.PerPage,
                result.Total,
                result.HasNext),
            cancellationToken);
    }
}

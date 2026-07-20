using ChatApp.Application.Users.Queries.GetUsers;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Users.GetList;

public sealed class GetUsersEndpoint : Endpoint<GetUsersRequest, UserListResponse>
{
    public override void Configure()
    {
        Get("/");
        Group<UsersGroup>();
        Summary(summary =>
        {
            summary.Summary = "List users";
            summary.Description = "Returns a searchable page of users excluding the authenticated user.";
            summary.Response<UserListResponse>(StatusCodes.Status200OK, "Users returned.");
        });
    }

    public override async Task HandleAsync(
        GetUsersRequest request,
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
                request.PageSize)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new UserListResponse(
                result.Items
                    .Select(user => new UserListItemResponse(user.Id, user.Username, user.Email))
                    .ToArray(),
                result.Page,
                result.PageSize,
                result.Total),
            cancellationToken);
    }
}

using ChatApp.Application.Conversations.Queries.GetConversations;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Index;

public sealed class IndexConversationsEndpoint
    : Endpoint<IndexConversationsRequest, PaginatedResponse<ConversationResponse>>
{
    public override void Configure()
    {
        Get("/");
        Group<ConversationsGroup>();
        Summary(summary =>
        {
            summary.Summary = "List accessible conversations";
            summary.Description = "Returns the authenticated user's conversations; system administrators can see every conversation.";
            summary.Response<PaginatedResponse<ConversationResponse>>(
                StatusCodes.Status200OK,
                "Conversations returned.");
        });
    }

    public override async Task HandleAsync(
        IndexConversationsRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetConversationsQuery(
                userId,
                request.Page,
                request.PerPage)
            .ExecuteAsync(cancellationToken);

        var response = new PaginatedResponse<ConversationResponse>(
            result.Items
                .Select(item => new ConversationResponse(
                    item.Id,
                    item.Name,
                    item.Type,
                    item.CreatorId,
                    ConversationResponseMapper.MapParticipants(item.Participants),
                    ConversationResponseMapper.MapLastMessage(item.LastMessage),
                    item.LastReadMessageId,
                    item.CreatedAt,
                    item.UpdatedAt))
                .ToArray(),
            result.Page,
            result.PerPage,
            result.Total,
            result.HasNext);

        await Send.OkAsync(response, cancellationToken);
    }
}

using ChatApp.Application.Conversations.Queries.GetConversations;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.GetList;

public sealed class GetConversationsEndpoint
    : EndpointWithoutRequest<IReadOnlyCollection<ConversationResponse>>
{
    public override void Configure()
    {
        Get("/");
        Group<ConversationsGroup>();
        Summary(summary =>
        {
            summary.Summary = "List accessible conversations";
            summary.Description = "Returns the authenticated user's conversations; system administrators can see every conversation.";
            summary.Response<IReadOnlyCollection<ConversationResponse>>(
                StatusCodes.Status200OK,
                "Conversations returned.");
        });
    }

    public override async Task HandleAsync(CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var results = await new GetConversationsQuery(userId)
            .ExecuteAsync(cancellationToken);

        var response = results
            .Select(result => new ConversationResponse(
                result.Id,
                result.Name,
                result.Type,
                result.CreatorId,
                ConversationResponseMapper.MapParticipants(result.Participants),
                ConversationResponseMapper.MapLastMessage(result.LastMessage),
                result.LastReadMessageId,
                result.CreatedAt,
                result.UpdatedAt))
            .ToArray();

        await Send.OkAsync(response, cancellationToken);
    }
}

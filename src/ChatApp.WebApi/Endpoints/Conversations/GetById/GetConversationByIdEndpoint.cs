using ChatApp.Application.Conversations.Queries.GetConversationById;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.GetById;

public sealed class GetConversationByIdEndpoint
    : Endpoint<GetConversationByIdRequest, ConversationResponse>
{
    public override void Configure()
    {
        Get("{conversationId:guid}");
        Group<ConversationsGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get a conversation by id";
            summary.Description = "Returns a participant's conversation or any conversation for a system administrator.";
            summary.Response<ConversationResponse>(StatusCodes.Status200OK, "Conversation found.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
        });
    }

    public override async Task HandleAsync(
        GetConversationByIdRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetConversationByIdQuery(request.ConversationId, userId)
            .ExecuteAsync(cancellationToken);

        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(
            new ConversationResponse(
                result.Id,
                result.Name,
                result.Type,
                result.CreatorId,
                ConversationResponseMapper.MapParticipants(result.Participants),
                ConversationResponseMapper.MapLastMessage(result.LastMessage),
                result.LastReadMessageId,
                result.CreatedAt,
                result.UpdatedAt),
            cancellationToken);
    }
}

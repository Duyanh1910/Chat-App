using ChatApp.Application.Messages.Queries.GetMessages;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.Index;

public sealed class IndexMessagesEndpoint
    : Endpoint<IndexMessagesRequest, MessageListResponse>
{
    public override void Configure()
    {
        Get("/");
        Group<MessagesGroup>();
        Summary(summary =>
        {
            summary.Summary = "List conversation messages";
            summary.Description = "Returns messages only when the authenticated user belongs to the conversation.";
            summary.Response<MessageListResponse>(StatusCodes.Status200OK, "Messages returned.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
        });
    }

    public override async Task HandleAsync(
        IndexMessagesRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        MessageCursorCodec.TryDecode(request.Cursor, out var cursor);

        var result = await new GetMessagesQuery(
                request.ConversationId,
                userId,
                cursor,
                request.Limit)
            .ExecuteAsync(cancellationToken);

        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(
            new MessageListResponse(
                result.Items.Select(item => MessageResponseMapper.Map(item, userId)).ToArray(),
                result.NextCursor is null ? null : MessageCursorCodec.Encode(result.NextCursor)),
            cancellationToken);
    }
}

using ChatApp.Application.Conversations.Commands.MarkConversationRead;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.MarkRead;

public sealed class MarkConversationReadEndpoint
    : Endpoint<MarkConversationReadRequest, MarkConversationReadResponse>
{
    public override void Configure()
    {
        Put("{conversationId:guid}/read");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Mark a conversation as read";
            summary.Description = "Moves the authenticated user's read position to the latest message.";
            summary.Response<MarkConversationReadResponse>(StatusCodes.Status200OK, "Read position updated.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found or access denied.");
        });
    }

    public override async Task HandleAsync(
        MarkConversationReadRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new MarkConversationReadCommand(request.ConversationId, userId)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new MarkConversationReadResponse(
                result.ConversationId,
                result.LastReadMessageId),
            cancellationToken);
    }
}

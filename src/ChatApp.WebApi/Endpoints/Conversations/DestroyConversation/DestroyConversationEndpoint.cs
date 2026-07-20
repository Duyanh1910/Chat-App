using ChatApp.Application.Conversations.Commands.DestroyConversation;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.DestroyConversation;

public sealed class DestroyConversationEndpoint : Endpoint<DestroyConversationRequest>
{
    public override void Configure()
    {
        Delete("{conversationId:guid}");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Delete a group conversation";
            summary.Description = "Permanently deletes a group conversation. Only its owner can perform this operation.";
            summary.Response(StatusCodes.Status204NoContent, "Group conversation deleted.");
            summary.Response(StatusCodes.Status400BadRequest, "Direct conversations cannot be deleted this way.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "Only the group owner can delete it.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
            summary.Response(StatusCodes.Status409Conflict, "The conversation was changed concurrently.");
        });
    }

    public override async Task HandleAsync(
        DestroyConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        await new DestroyConversationCommand(request.ConversationId, userId)
            .ExecuteAsync(cancellationToken);

        await Send.NoContentAsync(cancellationToken);
    }
}

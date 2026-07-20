using ChatApp.Application.Conversations.Commands.LeaveConversation;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.LeaveConversation;

public sealed class LeaveConversationEndpoint
    : Endpoint<LeaveConversationRequest>
{
    public override void Configure()
    {
        Delete("{conversationId:guid}/participants/me");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Leave a conversation";
            summary.Description = "A group owner must transfer ownership when other participants remain.";
            summary.Response(StatusCodes.Status204NoContent, "The authenticated user left the conversation.");
            summary.Response(StatusCodes.Status400BadRequest, "Ownership transfer details are invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation or participant not found.");
            summary.Response(StatusCodes.Status409Conflict, "A participant role was changed concurrently.");
        });
    }

    public override async Task HandleAsync(
        LeaveConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        await new LeaveConversationCommand(
                request.ConversationId,
                userId,
                request.TransferOwnershipToUserId)
            .ExecuteAsync(cancellationToken);

        await Send.NoContentAsync(cancellationToken);
    }
}

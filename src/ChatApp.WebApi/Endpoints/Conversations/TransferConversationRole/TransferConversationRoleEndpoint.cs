using ChatApp.Application.Conversations.Commands.TransferConversationRole;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.TransferConversationRole;

public sealed class TransferConversationRoleEndpoint
    : Endpoint<TransferConversationRoleRequest>
{
    public override void Configure()
    {
        Patch("{conversationId:guid}/participants/{targetUserId:guid}/role");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Change a conversation participant role";
            summary.Description = "Conversation owners and system administrators can change participant roles. Assigning Owner transfers ownership and demotes the previous owner to Admin.";
            summary.Response(StatusCodes.Status204NoContent, "Participant role changed.");
            summary.Response(StatusCodes.Status400BadRequest, "The requested role change is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "Only the conversation owner can change participant roles.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation or participant not found.");
            summary.Response(StatusCodes.Status409Conflict, "The participant role was changed concurrently.");
        });
    }

    public override async Task HandleAsync(
        TransferConversationRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        await new TransferConversationRoleCommand(
                request.ConversationId,
                userId,
                request.TargetUserId,
                request.Role)
            .ExecuteAsync(cancellationToken);

        await Send.NoContentAsync(cancellationToken);
    }
}

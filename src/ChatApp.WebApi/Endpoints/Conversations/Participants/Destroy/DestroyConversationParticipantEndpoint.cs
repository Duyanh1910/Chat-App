using ChatApp.Application.Conversations.Commands.KickConversationMember;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Destroy;

public sealed class DestroyConversationParticipantEndpoint
    : Endpoint<DestroyConversationParticipantRequest>
{
    public override void Configure()
    {
        Delete("{conversationId:guid}/participants/{targetUserId:guid}");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Remove a participant from a group conversation";
            summary.Description = "Conversation owners can remove admins or members, conversation admins can remove members, and system administrators can remove any participant.";
            summary.Response(StatusCodes.Status204NoContent, "Participant removed.");
            summary.Response(StatusCodes.Status400BadRequest, "The operation is invalid for this conversation.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The authenticated user cannot remove this participant.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation or participant not found.");
            summary.Response(StatusCodes.Status409Conflict, "The participant was changed concurrently.");
        });
    }

    public override async Task HandleAsync(
        DestroyConversationParticipantRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        await new KickConversationMemberCommand(
                request.ConversationId,
                userId,
                request.TargetUserId)
            .ExecuteAsync(cancellationToken);

        await Send.NoContentAsync(cancellationToken);
    }
}

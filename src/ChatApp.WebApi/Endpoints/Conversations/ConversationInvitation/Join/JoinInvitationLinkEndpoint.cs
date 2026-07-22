using ChatApp.Application.Conversations.Commands.ConversationInvitation.Join;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Conversations;
using ChatApp.WebApi.Endpoints.Conversations.GetById;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Join;

public sealed class JoinInvitationLinkEndpoint
    : Endpoint<JoinInvitationLinkRequest, JoinInvitationLinkResponse>
{
    public override void Configure()
    {
        Post("invitations/{token}/join");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Join a conversation using an invitation link";
            summary.Description = "Adds the authenticated user to a group conversation when the invitation link is valid.";
            summary.Response<JoinInvitationLinkResponse>(StatusCodes.Status201Created, "Conversation joined.");
            summary.Response(StatusCodes.Status400BadRequest, "The invitation is expired or unavailable.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status404NotFound, "Invitation not found.");
            summary.Response(StatusCodes.Status409Conflict, "The authenticated user is already a participant.");
        });
    }

    public override async Task HandleAsync(
        JoinInvitationLinkRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new JoinInvitationLinkCommand(request.Token, userId)
            .ExecuteAsync(cancellationToken);

        var response = new JoinInvitationLinkResponse(
            result.ConversationId,
            result.UserId,
            result.Role,
            result.JoinedAt);

        await Send.CreatedAtAsync<GetConversationByIdEndpoint>(
            new { conversationId = result.ConversationId },
            response,
            cancellation: cancellationToken);
    }
}

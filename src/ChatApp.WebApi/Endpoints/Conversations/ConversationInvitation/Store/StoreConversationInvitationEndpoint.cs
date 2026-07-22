using ChatApp.Application.Conversations.Commands.ConversationInvitation.Create;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Conversations;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.ConversationInvitation.Store;

public sealed class StoreConversationInvitationEndpoint
    : Endpoint<StoreConversationInvitationRequest, StoreConversationInvitationResponse>
{
    public override void Configure()
    {
        Post("{conversationId:guid}/invitations");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Create a conversation invitation link";
            summary.Description = "Creates an open invitation link for a group conversation. System administrators do not need to be participants.";
            summary.Response<StoreConversationInvitationResponse>(StatusCodes.Status201Created, "Invitation link created.");
            summary.Response(StatusCodes.Status400BadRequest, "The request is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The authenticated user cannot create invitation links.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
        });
    }

    public override async Task HandleAsync(
        StoreConversationInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new CreateInvitationLinkCommand(
                request.ConversationId,
                userId,
                request.ExpiresAt,
                request.MaxUses)
            .ExecuteAsync(cancellationToken);

        var invitationUrl = $"/invite/{result.Token}";
        var response = new StoreConversationInvitationResponse(
            result.Id,
            result.ConversationId,
            result.InvitedByUserId,
            result.Token,
            invitationUrl,
            result.Status,
            result.ExpiresAt,
            result.MaxUses,
            result.UsesCount,
            result.CreatedAt);

        HttpContext.Response.Headers.Location = invitationUrl;
        await Send.ResponseAsync(response, StatusCodes.Status201Created, cancellationToken);
    }
}

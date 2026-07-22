using ChatApp.Application.Conversations.Commands.AddConversationMember;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Conversations.Show;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Participants.Store;

public sealed class StoreConversationParticipantEndpoint
    : Endpoint<StoreConversationParticipantRequest, StoreConversationParticipantResponse>
{
    public override void Configure()
    {
        Post("{conversationId:guid}/participants");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Add a member to a group conversation";
            summary.Description = "Adds an existing user as a member. Conversation owners/admins and system administrators can perform this operation.";
            summary.Response<StoreConversationParticipantResponse>(StatusCodes.Status201Created, "Member added.");
            summary.Response(StatusCodes.Status400BadRequest, "The operation is invalid for this conversation.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The authenticated user cannot add members.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation or user not found.");
            summary.Response(StatusCodes.Status409Conflict, "The user is already a participant.");
        });
    }

    public override async Task HandleAsync(
        StoreConversationParticipantRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new AddConversationMemberCommand(
                request.ConversationId,
                userId,
                request.UserId)
            .ExecuteAsync(cancellationToken);

        var response = new StoreConversationParticipantResponse(
            result.UserId,
            result.Username,
            result.Role,
            result.JoinedAt);

        await Send.CreatedAtAsync<ShowConversationEndpoint>(
            new { conversationId = result.ConversationId },
            response,
            cancellation: cancellationToken);
    }
}

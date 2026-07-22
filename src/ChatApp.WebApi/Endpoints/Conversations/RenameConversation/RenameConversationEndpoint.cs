using ChatApp.Application.Conversations.Commands.RenameConversation;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.RenameConversation;

public sealed class RenameConversationEndpoint
    : Endpoint<RenameConversationRequest, RenameConversationResponse>
{
    public override void Configure()
    {
        Patch("{conversationId:guid}");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Rename a group conversation";
            summary.Description = "Changes a group name. Conversation owners/admins and system administrators can perform this operation.";
            summary.Response<RenameConversationResponse>(StatusCodes.Status200OK, "Group renamed.");
            summary.Response(StatusCodes.Status400BadRequest, "The name or conversation type is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "The authenticated user cannot rename this group.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
        });
    }

    public override async Task HandleAsync(
        RenameConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new RenameConversationCommand(
                request.ConversationId,
                userId,
                request.Name)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new RenameConversationResponse(
                result.ConversationId,
                result.Name,
                result.UpdatedAt),
            cancellationToken);
    }
}

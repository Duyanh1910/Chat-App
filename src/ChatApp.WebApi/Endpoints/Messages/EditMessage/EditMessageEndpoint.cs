using ChatApp.Application.Messages.Commands.EditMessage;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.EditMessage;

public sealed class EditMessageEndpoint
    : Endpoint<EditMessageRequest, EditMessageResponse>
{
    public override void Configure()
    {
        Patch("{messageId:guid}");
        Group<MessagesGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Edit a message";
            summary.Description = "Changes the text content of a message. Only its sender can edit it.";
            summary.Response<EditMessageResponse>(StatusCodes.Status200OK, "Message edited.");
            summary.Response(StatusCodes.Status400BadRequest, "The request is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status403Forbidden, "Only the sender can edit the message.");
            summary.Response(StatusCodes.Status404NotFound, "Message not found.");
        });
    }

    public override async Task HandleAsync(
        EditMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }
        var result = await new EditMessageCommand(
                request.ConversationId,
                request.MessageId,
                userId,
                request.Content)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new EditMessageResponse(
                result.ConversationId,
                result.MessageId,
                result.UserId,
                result.Content,
                result.UpdatedAt),
            cancellationToken);
    }
}

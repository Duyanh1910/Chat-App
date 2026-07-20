using ChatApp.Application.Messages.Commands.SetReaction;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.Reactions;

public sealed class AddReactionEndpoint : Endpoint<SetReactionRequest, ReactionUpdateResponse>
{
    public override void Configure()
    {
        Put("{messageId:guid}/reactions/{emoji}");
        Group<MessagesGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Add a message reaction";
            summary.Description = "Idempotently adds one supported emoji for the authenticated user.";
            summary.Response<ReactionUpdateResponse>(StatusCodes.Status200OK, "Reaction added.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation or message not found.");
        });
    }

    public override async Task HandleAsync(
        SetReactionRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new SetReactionCommand(
                request.ConversationId,
                request.MessageId,
                userId,
                request.Emoji,
                true)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new ReactionUpdateResponse(
                result.MessageId,
                MessageResponseMapper.MapReactions(result.Reactions, userId)),
            cancellationToken);
    }
}

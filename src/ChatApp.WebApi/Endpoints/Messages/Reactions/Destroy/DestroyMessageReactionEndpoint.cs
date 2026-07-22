using ChatApp.Application.Messages.Commands.SetReaction;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.Reactions.Destroy;

public sealed class DestroyMessageReactionEndpoint
    : Endpoint<SetReactionRequest, ReactionUpdateResponse>
{
    public override void Configure()
    {
        Delete("{messageId:guid}/reactions/{emoji}");
        Group<MessagesGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Remove a message reaction";
            summary.Description = "Idempotently removes one emoji for the authenticated user.";
            summary.Response<ReactionUpdateResponse>(StatusCodes.Status200OK, "Reaction removed.");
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
                false)
            .ExecuteAsync(cancellationToken);

        await Send.OkAsync(
            new ReactionUpdateResponse(
                result.MessageId,
                MessageResponseMapper.MapReactions(result.Reactions, userId)),
            cancellationToken);
    }
}

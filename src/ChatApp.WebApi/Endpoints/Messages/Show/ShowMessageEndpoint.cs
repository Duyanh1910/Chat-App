using ChatApp.Application.Messages.Queries.GetMessageById;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.Show;

public sealed class ShowMessageEndpoint
    : Endpoint<ShowMessageRequest, MessageResponse>
{
    public override void Configure()
    {
        Get("{messageId:guid}");
        Group<MessagesGroup>();
        Summary(summary =>
        {
            summary.Summary = "Get a message by id";
            summary.Response<MessageResponse>(StatusCodes.Status200OK, "Message returned.");
            summary.Response(StatusCodes.Status404NotFound, "Message not found.");
        });
    }

    public override async Task HandleAsync(
        ShowMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetMessageByIdQuery(
                request.ConversationId,
                request.MessageId,
                userId)
            .ExecuteAsync(cancellationToken);

        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(
            MessageResponseMapper.Map(result, userId),
            cancellationToken);
    }
}

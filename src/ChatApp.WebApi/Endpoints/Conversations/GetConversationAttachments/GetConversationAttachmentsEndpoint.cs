using ChatApp.Application.Conversations.Queries.GetConversationAttachments;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.GetConversationAttachments;

public sealed class GetConversationAttachmentsEndpoint
    : Endpoint<GetConversationAttachmentsRequest, GetConversationAttachmentsResponse>
{
    public override void Configure()
    {
        Get("{conversationId:guid}/attachments");
        Group<ConversationsGroup>();
        Summary(summary =>
        {
            summary.Summary = "List conversation attachments";
            summary.Description = "Returns attachment metadata only when the authenticated user belongs to the conversation.";
            summary.Response<GetConversationAttachmentsResponse>(StatusCodes.Status200OK, "Attachments returned.");
            summary.Response(StatusCodes.Status400BadRequest, "The request is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
        });
    }

    public override async Task HandleAsync(
        GetConversationAttachmentsRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var result = await new GetConversationAttachmentsQuery(
                request.ConversationId,
                userId,
                request.Limit,
                request.Offset)
            .ExecuteAsync(cancellationToken);

        if (result is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.OkAsync(
            new GetConversationAttachmentsResponse(
                result.Items
                    .Select(attachment => new GetConversationAttachmentsItemResponse(
                        attachment.Id,
                        attachment.MessageId,
                        attachment.FileName,
                        attachment.ContentType,
                        attachment.FileSize,
                        $"/api/conversations/{request.ConversationId}/messages/{attachment.MessageId}/attachments/{attachment.Id}",
                        attachment.CreatedAt))
                    .ToArray(),
                result.Limit,
                result.Offset,
                result.Total),
            cancellationToken);
    }
}

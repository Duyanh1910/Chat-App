using ChatApp.Application.Messages.Queries.GetAttachment;
using ChatApp.Application.Messages.Services;
using ChatApp.WebApi.Authentication;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.DownloadAttachment;

public sealed class DownloadAttachmentEndpoint(IFileStorage fileStorage)
    : Endpoint<DownloadAttachmentRequest>
{
    public override void Configure()
    {
        Get("{messageId:guid}/attachments/{attachmentId:guid}");
        Group<MessagesGroup>();
        Summary(summary =>
        {
            summary.Summary = "Download a message attachment";
            summary.Description = "Streams an attachment only to conversation participants.";
            summary.Response(StatusCodes.Status200OK, "Attachment returned.");
            summary.Response(StatusCodes.Status404NotFound, "Attachment not found.");
        });
    }

    public override async Task HandleAsync(
        DownloadAttachmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var attachment = await new GetAttachmentQuery(
                request.ConversationId,
                request.MessageId,
                request.AttachmentId,
                userId)
            .ExecuteAsync(cancellationToken);

        if (attachment is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await using var stream = await fileStorage.OpenReadAsync(
            attachment.StorageKey,
            cancellationToken);

        if (stream is null)
        {
            await Send.NotFoundAsync(cancellationToken);
            return;
        }

        await Send.StreamAsync(
            stream,
            attachment.FileName,
            attachment.FileSize,
            attachment.ContentType,
            enableRangeProcessing: true,
            cancellation: cancellationToken);
    }
}

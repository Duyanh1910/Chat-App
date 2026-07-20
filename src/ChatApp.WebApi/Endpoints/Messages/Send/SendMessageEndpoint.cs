using ChatApp.Application.Messages.Commands.SendMessage;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Messages.GetById;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Messages.Send;

public sealed class SendMessageEndpoint : Endpoint<SendMessageRequest, MessageResponse>
{
    public override void Configure()
    {
        Post("/");
        Group<MessagesGroup>();
        AllowFileUploads();
        EnableAntiforgery();
        MaxRequestBodySize(MessageAttachmentPolicy.MaxRequestBodySizeBytes);
        Summary(summary =>
        {
            summary.Summary = "Send a message";
            summary.Description = "Sends text and up to ten validated attachments to a conversation.";
            summary.Response<MessageResponse>(StatusCodes.Status201Created, "Message sent.");
            summary.Response(StatusCodes.Status404NotFound, "Conversation not found.");
            summary.Response(StatusCodes.Status413PayloadTooLarge, "Upload is too large.");
        });
    }

    public override async Task HandleAsync(
        SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var streams = request.Attachments
            .Select(attachment => attachment.OpenReadStream())
            .ToArray();

        try
        {
            var uploads = request.Attachments
                .Select((attachment, index) => new MessageAttachmentUpload(
                    streams[index],
                    Path.GetFileName(attachment.FileName),
                    MessageAttachmentPolicy.NormalizeContentType(attachment.ContentType),
                    attachment.Length,
                    MessageAttachmentPolicy.GetCanonicalExtension(attachment.ContentType)))
                .ToArray();

            var result = await new SendMessageCommand(
                    request.ConversationId,
                    userId,
                    request.Content,
                    request.ReplyToMessageId,
                    uploads)
                .ExecuteAsync(cancellationToken);
            var response = MessageResponseMapper.Map(result);

            await Send.CreatedAtAsync<GetMessageByIdEndpoint>(
                new
                {
                    conversationId = result.ConversationId,
                    messageId = result.Id
                },
                response,
                cancellation: cancellationToken);
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }
}

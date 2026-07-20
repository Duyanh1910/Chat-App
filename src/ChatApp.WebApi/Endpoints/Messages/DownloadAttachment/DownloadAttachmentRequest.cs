namespace ChatApp.WebApi.Endpoints.Messages.DownloadAttachment;

/// <summary>Route values for downloading a protected message attachment.</summary>
public sealed record DownloadAttachmentRequest
{
    public Guid ConversationId { get; init; }

    public Guid MessageId { get; init; }

    public Guid AttachmentId { get; init; }
}

namespace ChatApp.WebApi.Endpoints.Messages.Send;

/// <summary>Multipart form payload for sending a text message with optional attachments.</summary>
public sealed record SendMessageRequest
{
    public Guid ConversationId { get; init; }

    public string? Content { get; init; }

    public Guid? ReplyToMessageId { get; init; }

    public IFormFileCollection Attachments { get; init; } = new FormFileCollection();
}

namespace ChatApp.WebApi.Endpoints.Messages.Store;

/// <summary>Multipart form payload for sending a text message with optional attachments.</summary>
public sealed record StoreMessageRequest
{
    public Guid ConversationId { get; init; }

    public string? Content { get; init; }

    public Guid? ReplyToMessageId { get; init; }

    public IFormFileCollection Attachments { get; init; } = new FormFileCollection();
}

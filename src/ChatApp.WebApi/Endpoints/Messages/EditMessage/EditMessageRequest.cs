namespace ChatApp.WebApi.Endpoints.Messages.EditMessage;

/// <summary>Payload for changing the text content of an existing message.</summary>
public sealed record EditMessageRequest
{
    public Guid ConversationId { get; init; }

    public Guid MessageId { get; init; }

    public string Content { get; init; } = string.Empty;
}

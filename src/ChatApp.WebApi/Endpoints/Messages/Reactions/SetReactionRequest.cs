namespace ChatApp.WebApi.Endpoints.Messages.Reactions;

/// <summary>Route values used to add or remove a message reaction.</summary>
public sealed record SetReactionRequest
{
    public Guid ConversationId { get; init; }

    public Guid MessageId { get; init; }

    public string Emoji { get; init; } = string.Empty;
}

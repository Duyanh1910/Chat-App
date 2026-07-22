namespace ChatApp.WebApi.Endpoints.Messages.Show;

/// <summary>Route values for retrieving one message.</summary>
public sealed record ShowMessageRequest
{
    public Guid ConversationId { get; init; }

    public Guid MessageId { get; init; }
}

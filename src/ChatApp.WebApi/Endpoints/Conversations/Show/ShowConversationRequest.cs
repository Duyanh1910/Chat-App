namespace ChatApp.WebApi.Endpoints.Conversations.Show;

/// <summary>Route values for retrieving a conversation.</summary>
public sealed record ShowConversationRequest
{
    public Guid ConversationId { get; init; }
}

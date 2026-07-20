namespace ChatApp.WebApi.Endpoints.Conversations.GetById;

/// <summary>Route values for retrieving a conversation.</summary>
public sealed record GetConversationByIdRequest
{
    public Guid ConversationId { get; init; }
}

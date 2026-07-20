namespace ChatApp.WebApi.Endpoints.Messages.GetList;

/// <summary>Route and cursor values for retrieving conversation messages.</summary>
public sealed record GetMessagesRequest
{
    public Guid ConversationId { get; init; }

    public string? Cursor { get; init; }

    public int Limit { get; init; } = 30;
}

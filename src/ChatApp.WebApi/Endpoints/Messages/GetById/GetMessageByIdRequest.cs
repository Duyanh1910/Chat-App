namespace ChatApp.WebApi.Endpoints.Messages.GetById;

/// <summary>Route values for retrieving one message.</summary>
public sealed record GetMessageByIdRequest
{
    public Guid ConversationId { get; init; }

    public Guid MessageId { get; init; }
}

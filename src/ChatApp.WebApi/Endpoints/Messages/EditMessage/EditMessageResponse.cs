namespace ChatApp.WebApi.Endpoints.Messages.EditMessage;

/// <summary>Represents the updated text and timestamp of an edited message.</summary>
public sealed record EditMessageResponse(
    Guid ConversationId,
    Guid MessageId,
    Guid UserId,
    string Content,
    DateTimeOffset UpdatedAt);

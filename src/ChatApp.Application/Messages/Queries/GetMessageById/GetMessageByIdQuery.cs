using FastEndpoints;

namespace ChatApp.Application.Messages.Queries.GetMessageById;

public sealed record GetMessageByIdQuery(
    Guid ConversationId,
    Guid MessageId,
    Guid UserId)
    : ICommand<MessageResult?>;

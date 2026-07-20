using FastEndpoints;

namespace ChatApp.Application.Messages.Queries.GetMessages;

public sealed record GetMessagesQuery(
    Guid ConversationId,
    Guid UserId,
    MessagePageCursor? Cursor,
    int Limit)
    : ICommand<GetMessagesResult?>;

public sealed record MessagePageCursor(
    DateTimeOffset CreatedAt,
    Guid Id);

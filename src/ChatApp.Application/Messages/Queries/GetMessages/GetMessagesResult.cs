namespace ChatApp.Application.Messages.Queries.GetMessages;

public sealed record GetMessagesResult(
    IReadOnlyCollection<MessageResult> Items,
    MessagePageCursor? NextCursor);

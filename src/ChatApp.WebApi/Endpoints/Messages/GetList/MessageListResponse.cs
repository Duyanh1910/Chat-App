namespace ChatApp.WebApi.Endpoints.Messages.GetList;

/// <summary>Cursor-paginated messages returned in chronological order.</summary>
public sealed record MessageListResponse(
    IReadOnlyCollection<MessageResponse> Items,
    string? NextCursor);

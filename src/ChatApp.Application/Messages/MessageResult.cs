using ChatApp.Domain.Entities;

namespace ChatApp.Application.Messages;

public sealed record MessageResult(
    Guid Id,
    Guid ConversationId,
    UserSummaryResult Sender,
    string Content,
    MessageType Type,
    ReplyPreviewResult? ReplyTo,
    IReadOnlyCollection<MessageAttachmentResult> Attachments,
    IReadOnlyCollection<MessageReactionResult> Reactions,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UserSummaryResult(
    Guid Id,
    string Username);

public sealed record ReplyPreviewResult(
    Guid Id,
    UserSummaryResult Sender,
    string Content,
    MessageType Type);

public sealed record MessageReactionResult(
    Guid UserId,
    string Username,
    string Emoji);

public sealed record MessageAttachmentResult(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSize);

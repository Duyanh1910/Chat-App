using ChatApp.Application.Messages;
using ChatApp.Domain.Entities;

namespace ChatApp.WebApi.Endpoints.Messages;

/// <summary>Compact user information displayed in chat.</summary>
public sealed record UserSummaryResponse(
    Guid Id,
    string Username);

/// <summary>Compact information about the message being replied to.</summary>
public sealed record ReplyPreviewResponse(
    Guid Id,
    UserSummaryResponse Sender,
    string Content,
    MessageType Type);

/// <summary>Aggregated users who reacted with one emoji.</summary>
public sealed record ReactionSummaryResponse(
    string Emoji,
    int Count,
    bool ReactedByCurrentUser,
    IReadOnlyCollection<UserSummaryResponse> Users);

/// <summary>Represents the current reaction state for one message.</summary>
public sealed record ReactionUpdateResponse(
    Guid MessageId,
    IReadOnlyCollection<ReactionSummaryResponse> Reactions);

/// <summary>Represents a chat message visible to a conversation participant.</summary>
public sealed record MessageResponse(
    Guid Id,
    Guid ConversationId,
    UserSummaryResponse Sender,
    string Content,
    MessageType Type,
    ReplyPreviewResponse? ReplyTo,
    IReadOnlyCollection<MessageAttachmentResponse> Attachments,
    IReadOnlyCollection<ReactionSummaryResponse> Reactions,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Represents a protected attachment belonging to a message.</summary>
public sealed record MessageAttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSize,
    string DownloadUrl);

public static class MessageResponseMapper
{
    public static MessageResponse Map(MessageResult result, Guid? currentUserId = null)
    {
        return new MessageResponse(
            result.Id,
            result.ConversationId,
            MapUser(result.Sender),
            result.Content,
            result.Type,
            result.ReplyTo is null
                ? null
                : new ReplyPreviewResponse(
                    result.ReplyTo.Id,
                    MapUser(result.ReplyTo.Sender),
                    result.ReplyTo.Content,
                    result.ReplyTo.Type),
            result.Attachments
                .Select(attachment => new MessageAttachmentResponse(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.FileSize,
                    $"/api/conversations/{result.ConversationId}/messages/{result.Id}/attachments/{attachment.Id}"))
                .ToArray(),
            MapReactions(result.Reactions, currentUserId),
            result.CreatedAt,
            result.UpdatedAt);
    }

    public static IReadOnlyCollection<ReactionSummaryResponse> MapReactions(
        IEnumerable<MessageReactionResult> reactions,
        Guid? currentUserId = null)
    {
        return reactions
            .GroupBy(reaction => reaction.Emoji)
            .OrderBy(group => group.Key)
            .Select(group => new ReactionSummaryResponse(
                group.Key,
                group.Count(),
                currentUserId is not null && group.Any(item => item.UserId == currentUserId),
                group
                    .Select(item => new UserSummaryResponse(item.UserId, item.Username))
                    .OrderBy(user => user.Username)
                    .ToArray()))
            .ToArray();
    }

    private static UserSummaryResponse MapUser(UserSummaryResult user)
    {
        return new UserSummaryResponse(user.Id, user.Username);
    }
}

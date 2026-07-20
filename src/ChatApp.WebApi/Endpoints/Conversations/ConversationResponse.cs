using ChatApp.Application.Conversations.Queries.GetConversations;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;

namespace ChatApp.WebApi.Endpoints.Conversations;

/// <summary>A participant visible in a conversation.</summary>
public sealed record ConversationParticipantResponse(
    Guid Id,
    string Username,
    ConversationRole Role);

/// <summary>A compact preview of the most recent message.</summary>
public sealed record ConversationLastMessageResponse(
    Guid Id,
    Guid SenderId,
    string SenderUsername,
    string Content,
    MessageType Type,
    bool HasAttachments,
    DateTimeOffset CreatedAt);

/// <summary>Represents a conversation returned by the API.</summary>
public sealed record ConversationResponse(
    Guid Id,
    string? Name,
    ConversationType Type,
    Guid CreatorId,
    IReadOnlyCollection<ConversationParticipantResponse> Participants,
    ConversationLastMessageResponse? LastMessage,
    Guid? LastReadMessageId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public static class ConversationResponseMapper
{
    public static IReadOnlyCollection<ConversationParticipantResponse> MapParticipants(
        IEnumerable<ConversationParticipantResult> participants)
    {
        return participants
            .Select(participant => new ConversationParticipantResponse(
                participant.Id,
                participant.Username,
                participant.Role))
            .ToArray();
    }

    public static ConversationLastMessageResponse? MapLastMessage(
        ConversationLastMessageResult? message)
    {
        return message is null
            ? null
            : new ConversationLastMessageResponse(
                message.Id,
                message.SenderId,
                message.SenderUsername,
                message.Content,
                message.Type,
                message.HasAttachments,
                message.CreatedAt);
    }
}

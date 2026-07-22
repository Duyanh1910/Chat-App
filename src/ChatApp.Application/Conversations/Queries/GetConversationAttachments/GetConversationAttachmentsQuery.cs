using FastEndpoints;

namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed record GetConversationAttachmentsQuery(
    Guid ConversationId,
    Guid UserId,
    int Limit = 10,
    int Offset = 0)
    : ICommand<GetConversationAttachmentsResult?>;

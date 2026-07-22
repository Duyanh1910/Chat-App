using ChatApp.Application.Common.Pagination;
using FastEndpoints;

namespace ChatApp.Application.Conversations.Queries.GetConversationAttachments;

public sealed record GetConversationAttachmentsQuery(
    Guid ConversationId,
    Guid UserId,
    int Page,
    int PerPage)
    : ICommand<PaginatedResult<GetConversationAttachmentsItem>?>;

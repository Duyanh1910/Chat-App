using ChatApp.Application.Common.Pagination;
using FastEndpoints;

namespace ChatApp.Application.Conversations.Queries.GetConversations;

public sealed record GetConversationsQuery(
    Guid UserId,
    int Page,
    int PerPage)
    : ICommand<PaginatedResult<GetConversationsResult>>;

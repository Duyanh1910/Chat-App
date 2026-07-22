using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Attachments.Index;

/// <summary>Route and pagination values for retrieving conversation attachments.</summary>
public sealed record IndexConversationAttachmentsRequest : IPaginationRequest
{
    public Guid ConversationId { get; init; }

    public int Page { get; init; } = PaginationDefaults.Page;

    [BindFrom("per_page")]
    public int PerPage { get; init; } = PaginationDefaults.PerPage;
}

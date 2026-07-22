using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Index;

public sealed class IndexConversationsRequestValidator : Validator<IndexConversationsRequest>
{
    public IndexConversationsRequestValidator()
    {
        this.AddPaginationRules();
    }
}

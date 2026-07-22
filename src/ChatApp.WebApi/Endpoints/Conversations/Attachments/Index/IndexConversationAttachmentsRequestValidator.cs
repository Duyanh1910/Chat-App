using ChatApp.WebApi.Common.Pagination;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.Attachments.Index;

public sealed class IndexConversationAttachmentsRequestValidator
    : Validator<IndexConversationAttachmentsRequest>
{
    public IndexConversationAttachmentsRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.ConversationId)
            .NotEmpty()
            .WithMessage("ConversationId cannot be empty");

        this.AddPaginationRules();
    }
}

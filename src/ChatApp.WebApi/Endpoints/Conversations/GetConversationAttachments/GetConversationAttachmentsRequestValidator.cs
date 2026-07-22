using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.GetConversationAttachments;

public sealed class GetConversationAttachmentsRequestValidator : Validator<GetConversationAttachmentsRequest>
{
    public GetConversationAttachmentsRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.ConversationId)
            .NotEmpty()
            .WithMessage("ConversationId cannot be empty");

        RuleFor(request => request.Limit)
            .InclusiveBetween(1, 100)
            .WithMessage("Limit must be between 1 and 100");

        RuleFor(request => request.Offset)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Offset must be greater than or equal to 0");
    }
}

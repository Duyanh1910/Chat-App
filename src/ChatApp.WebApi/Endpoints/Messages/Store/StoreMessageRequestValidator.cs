using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.Store;

public sealed class StoreMessageRequestValidator : Validator<StoreMessageRequest>
{
    public StoreMessageRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.Content)
            .MaximumLength(Message.ContentMaxLength);

        RuleFor(request => request.ReplyToMessageId)
            .Must(replyToMessageId => replyToMessageId is null || replyToMessageId != Guid.Empty)
            .WithMessage("ReplyToMessageId must be a non-empty GUID when provided.");

        RuleFor(request => request.Attachments)
            .NotNull()
            .Must(attachments => attachments.Count <= MessageAttachmentPolicy.MaxAttachmentCount)
            .WithMessage($"A message can contain at most {MessageAttachmentPolicy.MaxAttachmentCount} attachments.");

        RuleFor(request => request)
            .Must(request =>
                !string.IsNullOrWhiteSpace(request.Content) ||
                request.Attachments is { Count: > 0 })
            .WithName(nameof(StoreMessageRequest.Content))
            .WithMessage("A message must contain text or at least one attachment.");

        RuleForEach(request => request.Attachments)
            .Custom((attachment, context) =>
            {
                if (!MessageAttachmentPolicy.TryValidate(attachment, out var error))
                {
                    context.AddFailure(error);
                }
            })
            .When(request => request.Attachments is not null);
    }
}

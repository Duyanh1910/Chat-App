using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Messages.DownloadAttachment;

public sealed class DownloadAttachmentRequestValidator : Validator<DownloadAttachmentRequest>
{
    public DownloadAttachmentRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.MessageId)
            .NotEmpty();

        RuleFor(request => request.AttachmentId)
            .NotEmpty();
    }
}

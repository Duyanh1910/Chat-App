using ChatApp.WebApi.Endpoints.Messages;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Mail;

public sealed class SendEmailRequestValidator : Validator<SendEmailRequest>
{
    private const int ContentMaxLength = 4_000;
    private const int SubjectMaxLength = 256;
    private const int MaxAttachments = 10;

    public SendEmailRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.RecipientEmail)
            .NotEmpty()
            .WithMessage("Recipient email is required.")
            .EmailAddress()
            .WithMessage("Recipient email is invalid.");

        RuleFor(request => request.Subject)
            .NotEmpty()
            .WithMessage("Subject is required.")
            .MaximumLength(SubjectMaxLength)
            .WithMessage($"Subject must contain {SubjectMaxLength} characters or fewer.");

        RuleFor(request => request.HtmlBody)
            .MaximumLength(ContentMaxLength)
            .WithMessage($"Body must contain {ContentMaxLength} characters or fewer.");

        RuleFor(request => request)
            .Must(request =>
                !string.IsNullOrWhiteSpace(request.HtmlBody) ||
                request.Attachments is { Count: > 0 })
            .WithName(nameof(SendEmailRequest.Attachments))
            .WithMessage("A message must contain text or at least one attachment.");

        RuleFor(request => request.Attachments!.Count)
            .LessThanOrEqualTo(MaxAttachments)
            .When(request => request.Attachments is not null);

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

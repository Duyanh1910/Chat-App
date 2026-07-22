using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Mail.Commands.SendEmail;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Messages;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ChatApp.WebApi.Endpoints.Mail;

public sealed class SendEmailEndpoint : Endpoint<SendEmailRequest>
{
    public override void Configure()
    {
        Post("/api/mail/send");
        AuthSchemes(CookieAuthenticationDefaults.AuthenticationScheme);
        AllowFileUploads();
        EnableAntiforgery();
        MaxRequestBodySize(MessageAttachmentPolicy.MaxRequestBodySizeBytes);
        Summary(summary =>
        {
            summary.Summary = "Send an email";
            summary.Description = "Sends an HTML email with up to ten validated attachments.";
            summary.Response(StatusCodes.Status204NoContent, "Email sent.");
            summary.Response(StatusCodes.Status400BadRequest, "The request is invalid.");
            summary.Response(StatusCodes.Status401Unauthorized, "Authentication is required.");
            summary.Response(StatusCodes.Status502BadGateway, "The email provider could not deliver the message.");
            summary.Response(StatusCodes.Status413PayloadTooLarge, "Upload is too large.");
        });
    }

    public override async Task HandleAsync(
        SendEmailRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out _))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        var attachments = new List<EmailAttachment>(request.Attachments?.Count ?? 0);
        try
        {
            if (request.Attachments is not null)
            {
                foreach (var file in request.Attachments)
                {
                    attachments.Add(new EmailAttachment(
                        Path.GetFileName(file.FileName),
                        MessageAttachmentPolicy.NormalizeContentType(file.ContentType),
                        file.OpenReadStream()));
                }
            }

            var email = new EmailMessage(
                request.RecipientEmail,
                request.Subject,
                request.HtmlBody ?? string.Empty,
                attachments);

            await new SendEmailCommand(email).ExecuteAsync(cancellationToken);
            await Send.NoContentAsync(cancellationToken);
        }
        finally
        {
            foreach (var attachment in attachments)
            {
                await attachment.Content.DisposeAsync();
            }
        }
    }
}

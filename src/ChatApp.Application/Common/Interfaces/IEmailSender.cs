namespace ChatApp.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}

public sealed record EmailMessage(
    string RecipientEmail,
    string Subject,
    string HtmlBody,
    IReadOnlyCollection<EmailAttachment>? Attachments = null);

public sealed record EmailAttachment(
    string FileName,
    string ContentType,
    Stream Content);
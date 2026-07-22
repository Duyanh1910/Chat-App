using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ChatApp.Application.Common.Services;

public sealed partial class EmailSenderService(
    ILogger<EmailSenderService> logger,
    IOptions<MailOptions> options) : IEmailSender
{
    private readonly MailOptions _options = options.Value;

    public async Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        var recipientDomain = GetRecipientDomain(message.RecipientEmail);

        try
        {
            await SendCoreAsync(message, cancellationToken);
            LogEmailSent(logger, _options.Host, _options.Port, recipientDomain);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogEmailDeliveryFailed(
                logger,
                exception,
                _options.Host,
                _options.Port,
                recipientDomain);
            throw new EmailDeliveryException(exception);
        }
    }

    private async Task SendCoreAsync(
        EmailMessage message,
        CancellationToken cancellationToken)
    {
        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(
            new MailboxAddress(_options.FromName, _options.FromEmail));

        mimeMessage.To.Add(
            MailboxAddress.Parse(message.RecipientEmail));

        mimeMessage.Subject = message.Subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = message.HtmlBody
        };

        if (message.Attachments is not null)
        {
            foreach (var attachment in message.Attachments)
            {
                if (attachment.Content.CanSeek)
                {
                    attachment.Content.Position = 0;
                }

                await bodyBuilder.Attachments.AddAsync(
                    attachment.FileName,
                    attachment.Content,
                    ContentType.Parse(attachment.ContentType),
                    cancellationToken);
            }
        }

        mimeMessage.Body = bodyBuilder.ToMessageBody();

        using var smtpClient = new SmtpClient();

        await smtpClient.ConnectAsync(
            _options.Host,
            _options.Port,
            SecureSocketOptions.StartTls,
            cancellationToken);

        await smtpClient.AuthenticateAsync(
            _options.Username,
            _options.Password,
            cancellationToken);

        await smtpClient.SendAsync(
            mimeMessage,
            cancellationToken);

        await smtpClient.DisconnectAsync(
            quit: true,
            cancellationToken);
    }

    private static string GetRecipientDomain(string recipientEmail)
    {
        var separatorIndex = recipientEmail.LastIndexOf('@');
        return separatorIndex >= 0 && separatorIndex < recipientEmail.Length - 1
            ? recipientEmail[(separatorIndex + 1)..].ToLowerInvariant()
            : "invalid";
    }

    [LoggerMessage(
        EventId = 1100,
        Level = LogLevel.Information,
        Message = "Email sent through SMTP server {SmtpHost}:{SmtpPort} to recipient domain {RecipientDomain}")]
    private static partial void LogEmailSent(
        ILogger logger,
        string smtpHost,
        int smtpPort,
        string recipientDomain);

    [LoggerMessage(
        EventId = 1101,
        Level = LogLevel.Error,
        Message = "Email delivery through SMTP server {SmtpHost}:{SmtpPort} to recipient domain {RecipientDomain} failed")]
    private static partial void LogEmailDeliveryFailed(
        ILogger logger,
        Exception exception,
        string smtpHost,
        int smtpPort,
        string recipientDomain);
}

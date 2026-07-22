using ChatApp.Application.Common.Interfaces;
using FastEndpoints;

namespace ChatApp.Application.Mail.Commands.SendEmail;

public sealed class SendEmailCommandHandler(IEmailSender emailSender)
    : ICommandHandler<SendEmailCommand, SendEmailResult>
{
    public async Task<SendEmailResult> ExecuteAsync(
        SendEmailCommand command,
        CancellationToken cancellationToken)
    {
        await emailSender.SendAsync(command.Message, cancellationToken);
        return new SendEmailResult(command.Message);
    }
}

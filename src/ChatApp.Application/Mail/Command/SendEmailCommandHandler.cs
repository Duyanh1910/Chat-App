using ChatApp.Application.Common.Interfaces;
using FastEndpoints;

namespace ChatApp.Application.Mail.Command;

public sealed class SendEmailCommandHandler(IEmailSender emailSender)
    : ICommandHandler<SendEmailCommand, SendEmailResult>
{
    public async Task<SendEmailResult> ExecuteAsync(SendEmailCommand command, CancellationToken ct)
    {
        await emailSender.SendAsync(command.Message, ct);
        return new SendEmailResult(command.Message);
    }
}

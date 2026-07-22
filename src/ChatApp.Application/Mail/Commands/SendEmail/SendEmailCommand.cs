using ChatApp.Application.Common.Interfaces;
using FastEndpoints;

namespace ChatApp.Application.Mail.Commands.SendEmail;

public sealed record SendEmailCommand(EmailMessage Message)
    : ICommand<SendEmailResult>;

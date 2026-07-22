using ChatApp.Application.Common.Interfaces;
using FastEndpoints;

namespace ChatApp.Application.Mail.Command;

public sealed record SendEmailCommand(EmailMessage Message)
    : ICommand<SendEmailResult>;

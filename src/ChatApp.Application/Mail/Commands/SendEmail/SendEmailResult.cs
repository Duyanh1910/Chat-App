using ChatApp.Application.Common.Interfaces;

namespace ChatApp.Application.Mail.Commands.SendEmail;

public sealed record SendEmailResult(EmailMessage Message);

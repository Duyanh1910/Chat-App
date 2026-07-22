using ChatApp.Application.Common.Interfaces;

namespace ChatApp.Application.Mail.Command;

public sealed record SendEmailResult
(EmailMessage Message);
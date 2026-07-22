using ChatApp.Application.Common.Interfaces;

namespace ChatApp.WebApi.Endpoints.Mail;

public sealed record SendEmailRequest
{
    public required string RecipientEmail { get; init; }
    public required string Subject { get; init; }
    public string? HtmlBody { get; init; }
    public IFormFileCollection? Attachments { get; init; } = new FormFileCollection();
}
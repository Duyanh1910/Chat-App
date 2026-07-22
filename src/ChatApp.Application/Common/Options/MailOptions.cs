using System.ComponentModel.DataAnnotations;

namespace ChatApp.Application.Common.Options;

public sealed class MailOptions
{
    public const string SectionName = "Mail";

    [Required, MaxLength(253)]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65_535)]
    public int Port { get; init; }

    [Required, MaxLength(320)]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required, EmailAddress]
    public string FromEmail { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string FromName { get; init; } = string.Empty;
}

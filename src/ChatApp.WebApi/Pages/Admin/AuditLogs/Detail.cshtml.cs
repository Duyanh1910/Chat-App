using System.Globalization;
using System.Text.Json;
using ChatApp.Application.AuditLogs.Queries;
using ChatApp.Domain.Entities;
using ChatApp.WebApi.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChatApp.WebApi.Pages.Admin.AuditLogs;

[Authorize(Roles = Role.AdminName)]
public sealed class DetailModel(GetAuditLogByIdQueryHandler queryHandler) : PageModel
{
    private static readonly JsonSerializerOptions IndentedJsonOptions = new()
    {
        WriteIndented = true
    };

    public GetAuditLogResult AuditLog { get; private set; } = null!;

    public string OldValues { get; private set; } = string.Empty;

    public string NewValues { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        var result = await queryHandler.ExecuteAsync(
            new GetAuditLogByIdQuery(requestingUserId, id),
            cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        AuditLog = result;
        OldValues = FormatJson(result.OldValues);
        NewValues = FormatJson(result.NewValues);

        return Page();
    }

    public static string FormatUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss.fff 'UTC'", CultureInfo.InvariantCulture);
    }

    private static string FormatJson(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "—";
        }

        try
        {
            using var document = JsonDocument.Parse(value);
            return JsonSerializer.Serialize(document.RootElement, IndentedJsonOptions);
        }
        catch (JsonException)
        {
            return value;
        }
    }
}

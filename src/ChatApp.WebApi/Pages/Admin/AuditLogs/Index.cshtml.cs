using System.Globalization;
using ChatApp.Application.AuditLog.Queries;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Diagnostic.AuditLog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChatApp.WebApi.Pages.Admin.AuditLogs;

[Authorize(Roles = Role.AdminName)]
public sealed class IndexModel(GetAuditLogQueryHandler queryHandler) : PageModel
{
    private static readonly string[] UtcDateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd'T'HH:mm:ss"
    ];

    [BindProperty(SupportsGet = true)]
    public Guid? UserId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Username { get; set; }

    [BindProperty(SupportsGet = true)]
    public EventType? EventType { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? AuditableType { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? AuditableId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Action { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? TraceId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? To { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Limit { get; set; } = 20;

    [BindProperty(SupportsGet = true)]
    public int Offset { get; set; }

    public GetAuditLogsResult? AuditLogs { get; private set; }

    public bool HasPreviousPage => Offset > 0;

    public bool HasNextPage => AuditLogs is not null && Offset + AuditLogs.Items.Count < AuditLogs.Total;

    public int PreviousOffset => Math.Max(0, Offset - Limit);

    public int NextOffset => Offset + Limit;

    public int FirstItemNumber => AuditLogs is { Total: > 0 } ? Offset + 1 : 0;

    public int LastItemNumber => AuditLogs is null ? 0 : Math.Min(Offset + AuditLogs.Items.Count, AuditLogs.Total);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        var from = ParseUtcDateTime(From, nameof(From));
        var to = ParseUtcDateTime(To, nameof(To));
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var request = new ListAuditLogRequest
        {
            UserId = UserId,
            Username = Username,
            EventType = EventType,
            AuditableType = AuditableType,
            AuditableId = AuditableId,
            Action = Action,
            TraceId = TraceId,
            From = from,
            To = to,
            Limit = Limit,
            Offset = Offset
        };
        var validationResult = await new ListAuditLogRequestValidator()
            .ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            foreach (var failure in validationResult.Errors)
            {
                ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
            }

            return Page();
        }

        AuditLogs = await queryHandler.ExecuteAsync(
            new GetAuditLogQuery(
                requestingUserId,
                request.UserId,
                request.Username,
                request.EventType,
                request.AuditableType,
                request.AuditableId,
                request.Action,
                request.TraceId,
                request.From,
                request.To,
                request.Limit,
                request.Offset),
            cancellationToken);

        return Page();
    }

    public Dictionary<string, string> GetRouteValues(int offset)
    {
        var routeValues = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["limit"] = Limit.ToString(CultureInfo.InvariantCulture),
            ["offset"] = offset.ToString(CultureInfo.InvariantCulture)
        };

        AddRouteValue(routeValues, "userId", UserId?.ToString());
        AddRouteValue(routeValues, "username", Username);
        AddRouteValue(routeValues, "eventType", EventType?.ToString());
        AddRouteValue(routeValues, "auditableType", AuditableType);
        AddRouteValue(routeValues, "auditableId", AuditableId?.ToString());
        AddRouteValue(routeValues, "action", Action);
        AddRouteValue(routeValues, "traceId", TraceId);
        AddRouteValue(routeValues, "from", From);
        AddRouteValue(routeValues, "to", To);

        return routeValues;
    }

    public static string FormatUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
    }

    public static string Shorten(string value, int maximumLength = 16)
    {
        return value.Length <= maximumLength ? value : string.Concat(value.AsSpan(0, maximumLength), "…");
    }

    private DateTimeOffset? ParseUtcDateTime(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTimeOffset.TryParseExact(
                value,
                UtcDateTimeFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var result))
        {
            return result;
        }

        ModelState.AddModelError(propertyName, "Thời gian phải có định dạng hợp lệ.");
        return null;
    }

    private static void AddRouteValue(
        Dictionary<string, string> routeValues,
        string key,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            routeValues[key] = value;
        }
    }
}

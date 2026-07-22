using System.Globalization;
using ChatApp.Application.AuditLogs.Queries;
using ChatApp.Application.Common.Pagination;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Admin.AuditLogs;
using ChatApp.WebApi.Endpoints.Admin.AuditLogs.Index;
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

    public int PageNumber { get; private set; } = 1;

    public int PerPage { get; private set; } = 20;

    public PaginatedResult<GetAuditLogResult>? AuditLogs { get; private set; }

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => AuditLogs?.HasNext ?? false;

    public int PreviousPage => Math.Max(1, PageNumber - 1);

    public int NextPage => PageNumber + 1;

    public int FirstItemNumber => AuditLogs is { Total: > 0 }
        ? ((PageNumber - 1) * PerPage) + 1
        : 0;

    public int LastItemNumber => AuditLogs is null
        ? 0
        : Math.Min((PageNumber - 1) * PerPage + AuditLogs.Items.Count, AuditLogs.Total);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var requestingUserId))
        {
            return Unauthorized();
        }

        PageNumber = ParsePaginationValue("page", 1, nameof(PageNumber));
        PerPage = ParsePaginationValue("per_page", 20, nameof(PerPage));
        var from = ParseUtcDateTime(From, nameof(From));
        var to = ParseUtcDateTime(To, nameof(To));
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var request = new IndexAuditLogsRequest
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
            Page = PageNumber,
            PerPage = PerPage
        };
        var validationResult = await new IndexAuditLogsRequestValidator()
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
                request.Page,
                request.PerPage),
            cancellationToken);

        return Page();
    }

    public Dictionary<string, string> GetRouteValues(int page)
    {
        var routeValues = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
            ["per_page"] = PerPage.ToString(CultureInfo.InvariantCulture)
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

    private int ParsePaginationValue(
        string queryName,
        int defaultValue,
        string propertyName)
    {
        if (!Request.Query.TryGetValue(queryName, out var value) ||
            string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        if (int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var result))
        {
            return result;
        }

        ModelState.AddModelError(propertyName, $"{queryName} must be an integer.");
        return defaultValue;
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

using ChatApp.WebApi.Common.Pagination;
using ChatApp.Domain.Enums;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Index;

/// <summary>Filters and pagination for audit logs.</summary>
public sealed record IndexAuditLogsRequest : IPaginationRequest
{
    /// <summary>Exact identifier of the user who performed the action.</summary>
    public Guid? UserId { get; init; }

    /// <summary>Case-insensitive partial username of the user who performed the action.</summary>
    public string? Username { get; init; }

    /// <summary>Type of persistence event.</summary>
    public EventType? EventType { get; init; }

    /// <summary>CLR entity type recorded by the audit middleware.</summary>
    public string? AuditableType { get; init; }

    /// <summary>Identifier of the audited entity; requires <see cref="AuditableType"/>.</summary>
    public Guid? AuditableId { get; init; }

    /// <summary>Exact endpoint action name.</summary>
    public string? Action { get; init; }

    /// <summary>Exact distributed trace identifier.</summary>
    public string? TraceId { get; init; }

    /// <summary>Inclusive lower bound for creation time.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>Inclusive upper bound for creation time.</summary>
    public DateTimeOffset? To { get; init; }

    /// <summary>One-based page number.</summary>
    public int Page { get; init; } = PaginationDefaults.Page;

    /// <summary>Maximum number of audit logs to return per page.</summary>
    [BindFrom("per_page")]
    public int PerPage { get; init; } = PaginationDefaults.PerPage;
}

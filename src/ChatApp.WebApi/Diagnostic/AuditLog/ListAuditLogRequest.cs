using ChatApp.Domain.Enums;

namespace ChatApp.WebApi.Diagnostic.AuditLog;

/// <summary>Filters and pagination for audit logs.</summary>
public sealed record ListAuditLogRequest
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

    /// <summary>Maximum number of audit logs to return.</summary>
    public int Limit { get; init; } = 20;

    /// <summary>Number of matching audit logs to skip.</summary>
    public int Offset { get; init; }
}

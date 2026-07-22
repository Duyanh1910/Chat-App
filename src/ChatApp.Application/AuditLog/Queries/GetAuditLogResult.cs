namespace ChatApp.Application.AuditLog.Queries;

/// <summary>A page of audit logs.</summary>
public sealed record GetAuditLogsResult(
    IReadOnlyCollection<GetAuditLogResult> Items,
    int Limit,
    int Offset,
    int Total);

/// <summary>An audited persistence change.</summary>
public sealed record GetAuditLogResult(
    Guid Id,
    Guid? UserId,
    string? Username,
    string UserType,
    string Event,
    string Action,
    string AuditableType,
    Guid? AuditableId,
    string TraceId,
    string OldValues,
    string NewValues,
    string Url,
    string IpAddress,
    string UserAgent,
    string GitSha1,
    DateTimeOffset CreatedAt);

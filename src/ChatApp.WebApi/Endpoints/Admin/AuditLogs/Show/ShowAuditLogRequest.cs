namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs.Show;

/// <summary>Identifies an audit log.</summary>
public sealed record ShowAuditLogRequest
{
    /// <summary>Audit log identifier.</summary>
    public Guid AuditLogId { get; init; }
}

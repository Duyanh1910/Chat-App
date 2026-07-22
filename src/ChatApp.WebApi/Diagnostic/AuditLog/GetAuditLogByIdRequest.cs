namespace ChatApp.WebApi.Diagnostic.AuditLog;

/// <summary>Identifies an audit log.</summary>
public sealed record GetAuditLogByIdRequest
{
    /// <summary>Audit log identifier.</summary>
    public Guid AuditLogId { get; init; }
}

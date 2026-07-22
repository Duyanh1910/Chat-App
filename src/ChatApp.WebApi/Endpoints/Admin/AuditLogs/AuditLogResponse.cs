using ChatApp.Application.AuditLogs.Queries;

namespace ChatApp.WebApi.Endpoints.Admin.AuditLogs;

/// <summary>Represents an audited persistence change.</summary>
public sealed record AuditLogResponse(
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
    DateTimeOffset CreatedAt)
{
    public static AuditLogResponse FromResult(GetAuditLogResult result) =>
        new(
            result.Id,
            result.UserId,
            result.Username,
            result.UserType,
            result.Event,
            result.Action,
            result.AuditableType,
            result.AuditableId,
            result.TraceId,
            result.OldValues,
            result.NewValues,
            result.Url,
            result.IpAddress,
            result.UserAgent,
            result.GitSha1,
            result.CreatedAt);
}

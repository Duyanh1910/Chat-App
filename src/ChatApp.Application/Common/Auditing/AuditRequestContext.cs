namespace ChatApp.Application.Common.Auditing;

public sealed record AuditRequestContext(
    Guid? UserId,
    string UserType,
    string Action,
    string TraceId,
    string Url,
    string IpAddress,
    string UserAgent,
    string GitSha1);

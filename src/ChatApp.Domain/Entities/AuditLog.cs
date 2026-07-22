using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class AuditLog : BaseEntity
{
    public const int UserTypeMaxLength = 50;
    public const int EventMaxLength = 100;
    public const int ActionMaxLength = 100;
    public const int AuditableTypeMaxLength = 100;
    public const int TraceIdMaxLength = 100;
    public const int UrlMaxLength = 2_048;
    public const int IpAddressMaxLength = 64;
    public const int UserAgentMaxLength = 512;
    public const int GitSha1MaxLength = 40;

    private AuditLog()
    {
    }

    public AuditLog(
        Guid? userId,
        string userType,
        string eventName,
        string action,
        string auditableType,
        Guid? auditableId,
        string traceId,
        string oldValues,
        string newValues,
        string url,
        string ipAddress,
        string userAgent,
        string gitSha1)
    {
        UserId = userId;
        UserType = userType;
        Event = eventName;
        Action = action;
        AuditableType = auditableType;
        AuditableId = auditableId;
        TraceId = traceId;
        OldValues = oldValues;
        NewValues = newValues;
        Url = url;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        GitSha1 = gitSha1;
    }

    public Guid? UserId { get; private set; }

    public User? User { get; private set; }

    public string UserType { get; private set; } = string.Empty;

    public string Event { get; private set; } = string.Empty;

    public string Action { get; private set; } = string.Empty;

    public string AuditableType { get; private set; } = string.Empty;

    public Guid? AuditableId { get; private set; }

    public string TraceId { get; private set; } = string.Empty;

    public string OldValues { get; private set; } = string.Empty;

    public string NewValues { get; private set; } = string.Empty;

    public string Url { get; private set; } = string.Empty;

    public string IpAddress { get; private set; } = string.Empty;

    public string UserAgent { get; private set; } = string.Empty;

    public string GitSha1 { get; private set; } = string.Empty;
}

namespace ChatApp.Application.Common.Auditing;

public interface IAuditTrailSession
{
    Task PersistAsync(AuditRequestContext requestContext);
}

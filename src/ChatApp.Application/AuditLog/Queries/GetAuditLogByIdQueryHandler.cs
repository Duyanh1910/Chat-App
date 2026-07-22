using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.AuditLog.Queries;

public sealed class GetAuditLogByIdQueryHandler(IApplicationDbContext db)
    : ICommandHandler<GetAuditLogByIdQuery, GetAuditLogResult?>
{
    public Task<GetAuditLogResult?> ExecuteAsync(
        GetAuditLogByIdQuery command,
        CancellationToken cancellationToken)
    {
        return db.AuditLogs
            .AsNoTracking()
            .Where(auditLog => auditLog.Id == command.Id)
            .Select(auditLog => new GetAuditLogResult(
                auditLog.Id,
                auditLog.UserId,
                auditLog.User == null ? null : auditLog.User.Username,
                auditLog.UserType,
                auditLog.Event,
                auditLog.Action,
                auditLog.AuditableType,
                auditLog.AuditableId,
                auditLog.TraceId,
                auditLog.OldValues,
                auditLog.NewValues,
                auditLog.Url,
                auditLog.IpAddress,
                auditLog.UserAgent,
                auditLog.GitSha1,
                auditLog.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

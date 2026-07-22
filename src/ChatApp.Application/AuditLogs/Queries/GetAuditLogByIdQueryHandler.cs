using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.AuditLogs.Queries;

public sealed class GetAuditLogByIdQueryHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<GetAuditLogByIdQuery, GetAuditLogResult?>
{
    public async Task<GetAuditLogResult?> ExecuteAsync(
        GetAuditLogByIdQuery command,
        CancellationToken cancellationToken)
    {
        var isAdmin = await userRoleService.IsInRoleAsync(
            command.RequestingUserId,
            Role.AdminName,
            cancellationToken);
        if (!isAdmin)
        {
            throw new ForbiddenOperationException("Only system administrators can view audit logs.");
        }

        return await db.AuditLogs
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

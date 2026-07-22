using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Pagination;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.AuditLogs.Queries;

public sealed class GetAuditLogQueryHandler(
    IApplicationDbContext db,
    IUserRoleService userRoleService)
    : ICommandHandler<GetAuditLogQuery, PaginatedResult<GetAuditLogResult>>
{
    public async Task<PaginatedResult<GetAuditLogResult>> ExecuteAsync(
        GetAuditLogQuery command,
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

        var query = db.AuditLogs.AsNoTracking();

        if (command.UserId is { } userId)
        {
            query = query.Where(auditLog => auditLog.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(command.Username))
        {
            var normalizedUsername = command.Username.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // Translated by EF Core; StringComparison overloads are not SQL-translatable.
            query = query.Where(auditLog =>
                auditLog.User != null &&
                auditLog.User.Username.ToLower().Contains(normalizedUsername));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (command.EventType is { } eventType)
        {
            var eventName = eventType.ToString();
            query = query.Where(auditLog => auditLog.Event == eventName);
        }

        if (!string.IsNullOrWhiteSpace(command.AuditableType))
        {
            var auditableType = command.AuditableType.Trim();
            query = query.Where(auditLog => auditLog.AuditableType == auditableType);
        }

        if (command.AuditableId is { } auditableId)
        {
            query = query.Where(auditLog => auditLog.AuditableId == auditableId);
        }

        if (!string.IsNullOrWhiteSpace(command.Action))
        {
            var action = command.Action.Trim();
            query = query.Where(auditLog => auditLog.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(command.TraceId))
        {
            var traceId = command.TraceId.Trim();
            query = query.Where(auditLog => auditLog.TraceId == traceId);
        }

        if (command.From is { } from)
        {
            query = query.Where(auditLog => auditLog.CreatedAt >= from);
        }

        if (command.To is { } to)
        {
            query = query.Where(auditLog => auditLog.CreatedAt <= to);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(auditLog => auditLog.CreatedAt)
            .ThenByDescending(auditLog => auditLog.Id)
            .Skip((command.Page - 1) * command.PerPage)
            .Take(command.PerPage)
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
            .ToArrayAsync(cancellationToken);

        return new PaginatedResult<GetAuditLogResult>(
            items,
            command.Page,
            command.PerPage,
            total);
    }
}

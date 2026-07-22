using ChatApp.Application.Common.Pagination;
using ChatApp.Domain.Enums;
using FastEndpoints;

namespace ChatApp.Application.AuditLogs.Queries;

public sealed record GetAuditLogQuery(
    Guid RequestingUserId,
    Guid? UserId,
    string? Username,
    EventType? EventType,
    string? AuditableType,
    Guid? AuditableId,
    string? Action,
    string? TraceId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page,
    int PerPage)
    : ICommand<PaginatedResult<GetAuditLogResult>>;

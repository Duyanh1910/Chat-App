using FastEndpoints;

namespace ChatApp.Application.AuditLog.Queries;

public sealed record GetAuditLogByIdQuery(Guid RequestingUserId, Guid Id)
    : ICommand<GetAuditLogResult?>;

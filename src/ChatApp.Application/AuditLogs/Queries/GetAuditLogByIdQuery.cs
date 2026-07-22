using FastEndpoints;

namespace ChatApp.Application.AuditLogs.Queries;

public sealed record GetAuditLogByIdQuery(Guid RequestingUserId, Guid Id)
    : ICommand<GetAuditLogResult?>;

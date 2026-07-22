using FastEndpoints;

namespace ChatApp.Application.AuditLog.Queries;

public sealed record GetAuditLogByIdQuery(Guid Id) : ICommand<GetAuditLogResult?>;

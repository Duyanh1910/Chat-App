using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;

namespace ChatApp.Application.Database.Queries.GetDatabaseTables;

public sealed class GetDatabaseTablesQueryHandler(
    IDatabaseTableReader tableReader,
    IUserRoleService userRoleService)
    : ICommandHandler<GetDatabaseTablesQuery, GetDatabaseTablesResult>
{
    public async Task<GetDatabaseTablesResult> ExecuteAsync(
        GetDatabaseTablesQuery command, CancellationToken ct)
    {
        var isAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            ct);

        if (!isAdmin)
        {
            throw new ForbiddenOperationException(
                "Only system administrators can view database statistics.");
        }

        var tables = await tableReader.GetTablesAsync(ct);
        return new GetDatabaseTablesResult(tables);
    }
}

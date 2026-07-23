using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;

namespace ChatApp.Application.Database.Queries.GetDatabaseInfo;

public sealed class GetDatabaseInfoQueryHandler(
    IDatabaseReader databaseReader,
    IUserRoleService userRoleService)
    : ICommandHandler<GetDatabaseInfoQuery, GetDatabaseInfoResult>
{
    public async Task<GetDatabaseInfoResult> ExecuteAsync(
        GetDatabaseInfoQuery command, CancellationToken ct)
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

        var database = await databaseReader.GetAsync(ct);
        return database;
    }
}

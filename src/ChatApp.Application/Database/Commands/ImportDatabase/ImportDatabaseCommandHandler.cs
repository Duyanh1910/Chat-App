using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Domain.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Database.Commands.ImportDatabase;

public sealed class ImportDatabaseCommandHandler(
    IDatabaseImporter databaseImporter,
    IApplicationDbContext dbContext,
    IUserRoleService userRoleService,
    TimeProvider timeProvider)
    : ICommandHandler<ImportDatabaseCommand, ImportDatabaseResult>
{
    public async Task<ImportDatabaseResult> ExecuteAsync(
        ImportDatabaseCommand command,
        CancellationToken ct)
    {
        var isAdmin = await userRoleService.IsInRoleAsync(
            command.UserId,
            Role.AdminName,
            ct);

        if (!isAdmin)
        {
            throw new ForbiddenOperationException(
                "Only system administrators can import the database.");
        }

        var startTime = timeProvider.GetTimestamp();
        var importedAt = timeProvider.GetUtcNow();

        var output = await databaseImporter.ImportAsync(
            new DatabaseImportDefinition(
                command.Content,
                command.FileName,
                command.WipeBeforeImport,
                command.IgnoreError),
            ct);
        if (command.RunMigrationAfterImport)
        {
            await dbContext.Database.MigrateAsync(ct);
        }

        var duration = timeProvider.GetElapsedTime(startTime);
        return new ImportDatabaseResult(
            output.DatabaseName,
            command.FileName,
            output.BytesProcessed,
            duration,
            importedAt);
    }
}

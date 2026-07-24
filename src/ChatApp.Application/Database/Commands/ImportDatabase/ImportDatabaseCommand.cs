using FastEndpoints;
namespace ChatApp.Application.Database.Commands.ImportDatabase;

public sealed record ImportDatabaseCommand
(
    Guid UserId,
    Stream Content,
    string FileName,
    bool WipeBeforeImport,
    bool IgnoreError,
    bool RunMigrationAfterImport
    ) : ICommand<ImportDatabaseResult>;
using FastEndpoints;

namespace ChatApp.Application.Database.Commands.ExportDatabase;

public sealed record ExportDatabaseCommand(
    Guid UserId,
    bool ExportEntireDatabase,
    string? OutputFileName,
    IReadOnlyCollection<string>? Tables,
    IReadOnlyCollection<string>? ExcludeDataTables)
    : ICommand<ExportDatabaseResult>;

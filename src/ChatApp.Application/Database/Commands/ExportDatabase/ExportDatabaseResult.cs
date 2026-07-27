namespace ChatApp.Application.Database.Commands.ExportDatabase;

public sealed record ExportDatabaseResult(
    string FileName,
    long FileSize,
    Stream Content);

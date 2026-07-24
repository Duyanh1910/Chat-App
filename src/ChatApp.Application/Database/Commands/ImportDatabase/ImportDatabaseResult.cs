namespace ChatApp.Application.Database.Commands.ImportDatabase;

public sealed record ImportDatabaseResult
(
    string DatabaseName,
    string FileName,
    long FileSize,
    TimeSpan Duration,
    DateTimeOffset ImportedAt
    );
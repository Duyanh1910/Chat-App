namespace ChatApp.Application.Common.Interfaces;

public interface IDatabaseImporter
{
    Task<DatabaseImportOutcome> ImportAsync(
        DatabaseImportDefinition definition,
        CancellationToken cancellationToken);
}

public sealed record DatabaseImportDefinition(
    Stream Content,
    string FileName,
    bool WipeBeforeImport,
    bool IgnoreErrors);

public sealed record DatabaseImportOutcome(
    string DatabaseName,
    long BytesProcessed,
    TimeSpan Duration);

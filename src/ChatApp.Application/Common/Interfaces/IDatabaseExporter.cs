namespace ChatApp.Application.Common.Interfaces;

public interface IDatabaseExporter
{
    Task<DatabaseExportFile> ExportAsync(
        DatabaseExportDefinition definition,
        CancellationToken cancellationToken);
}

public sealed record DatabaseExportDefinition(
    IReadOnlyCollection<string>? Tables,
    IReadOnlyCollection<string> ExcludeDataTables);

public sealed record DatabaseExportFile(
    Stream Content,
    long FileSize);

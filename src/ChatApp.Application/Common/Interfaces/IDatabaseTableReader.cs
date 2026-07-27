using ChatApp.Application.Database.Queries.GetDatabaseTables;

namespace ChatApp.Application.Common.Interfaces;

public interface IDatabaseTableReader
{
    Task<List<DatabaseTableItemResult>> GetTablesAsync(
        CancellationToken cancellationToken);
}

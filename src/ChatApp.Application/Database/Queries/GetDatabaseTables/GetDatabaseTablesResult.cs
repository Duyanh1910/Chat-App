namespace ChatApp.Application.Database.Queries.GetDatabaseTables;

public sealed record DatabaseTableItemResult(
    string TableName,
    string Size,
    int Columns,
    int Keys);

public sealed record GetDatabaseTablesResult(
    IReadOnlyCollection<DatabaseTableItemResult> Tables);

namespace ChatApp.Application.Database.Queries.GetDatabaseInfo;

public sealed record GetDatabaseInfoResult(
    string DatabaseName,
    string DatabaseSize,
    int TotalTables,
    string PgsqlVersion);

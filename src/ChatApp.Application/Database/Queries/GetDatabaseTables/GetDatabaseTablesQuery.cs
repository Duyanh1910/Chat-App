using FastEndpoints;

namespace ChatApp.Application.Database.Queries.GetDatabaseTables;

public sealed record GetDatabaseTablesQuery(Guid UserId)
    : ICommand<GetDatabaseTablesResult>;

using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using ChatApp.Application.Database.Queries.GetDatabaseTables;

namespace ChatApp.Application.Common.Interfaces;

public interface IDatabaseReader
{
    Task<GetDatabaseInfoResult> GetAsync(
        CancellationToken cancellationToken);
}
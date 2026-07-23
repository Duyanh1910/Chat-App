using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Database.Queries.GetDatabaseInfo;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Persistence.Database;

public sealed class DatabaseInfoReader(ApplicationDbContext db) : IDatabaseReader
{
    public Task<GetDatabaseInfoResult> GetAsync(CancellationToken cancellationToken)
    {
        return db.Database
            .SqlQueryRaw<GetDatabaseInfoResult>($"""
                SELECT
                    current_database() AS "DatabaseName",
                    pg_size_pretty(
                        pg_database_size(current_database())
                    ) AS "DatabaseSize",
                    (
                        SELECT COUNT(*)::int
                        FROM information_schema.tables
                        WHERE table_schema = 'public'
                          AND table_type = 'BASE TABLE'
                    ) AS "TotalTables",
                    current_setting('server_version') AS "PgsqlVersion"
                """)
            .SingleAsync(cancellationToken);
    }
}

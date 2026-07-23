using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Database.Queries.GetDatabaseTables;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Persistence.Database;

public sealed class DatabaseTableReader(ApplicationDbContext db)
    : IDatabaseTableReader
{
    public Task<List<DatabaseTableItemResult>> GetTablesAsync(
        CancellationToken cancellationToken)
    {
        return db.Database
            .SqlQueryRaw<DatabaseTableItemResult>($"""
                SELECT
                    t.table_name AS "TableName",
                    pg_size_pretty(
                        pg_total_relation_size(
                            format(
                                '%I.%I',
                                t.table_schema,
                                t.table_name
                            )::regclass
                        )
                    ) AS "Size",
                    (
                        SELECT COUNT(*)::int
                        FROM information_schema.columns AS c
                        WHERE c.table_schema = t.table_schema
                          AND c.table_name = t.table_name
                    ) AS "Columns",
                    (
                        SELECT COUNT(*)::int
                        FROM information_schema.key_column_usage AS k
                        WHERE k.table_schema = t.table_schema
                          AND k.table_name = t.table_name
                    ) AS "Keys"
                FROM information_schema.tables AS t
                WHERE t.table_schema = 'public'
                  AND t.table_type = 'BASE TABLE'
                ORDER BY t.table_name
                """)
            .ToListAsync(cancellationToken);
    }
}

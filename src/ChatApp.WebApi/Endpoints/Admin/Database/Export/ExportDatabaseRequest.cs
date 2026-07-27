namespace ChatApp.WebApi.Endpoints.Admin.Database.Export;

/// <summary>
/// Selects the database content and download name for a PostgreSQL custom-format
/// export.
/// </summary>
public sealed record ExportDatabaseRequest
{
    /// <summary>
    /// When true, exports every public table. When false, <see cref="Tables"/>
    /// must contain at least one table.
    /// </summary>
    public bool ExportEntireDatabase { get; init; } = true;

    /// <summary>
    /// Optional download file name. Unsafe path and extension characters are
    /// normalized by the application.
    /// </summary>
    public string? OutputFileName { get; init; }

    /// <summary>
    /// Public tables to include when exporting selected tables.
    /// </summary>
    public IReadOnlyCollection<string> Tables { get; init; } = [];

    /// <summary>
    /// Included tables whose schema is exported without their row data.
    /// </summary>
    public IReadOnlyCollection<string> ExcludeDataTables { get; init; } = [];
}

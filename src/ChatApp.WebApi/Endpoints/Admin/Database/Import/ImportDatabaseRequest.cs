namespace ChatApp.WebApi.Endpoints.Admin.Database.Import;

public sealed record ImportDatabaseRequest
{
    public IFormFile File { get; init; } = default!;

    public bool WipeBeforeImport { get; init; }

    public bool IgnoreError { get; init; }

    public bool RunMigrationAfterImport { get; init; }
}

using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Database.Commands.ExportDatabase;
using ChatApp.Application.Database.Queries.GetDatabaseTables;

namespace ChatApp.Application.UnitTests;

public sealed class ExportDatabaseCommandHandlerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task ExecuteAsync_NormalizesTablesAndOutputFileName()
    {
        var exporter = new StubDatabaseExporter();
        var handler = CreateHandler(
            exporter,
            ["users", "messages"]);

        var result = await handler.ExecuteAsync(
            new ExportDatabaseCommand(
                UserId,
                ExportEntireDatabase: false,
                OutputFileName: "../My Backup_2026.sql",
                Tables: [" users ", "", "users", "messages"],
                ExcludeDataTables: [" messages ", "messages"]),
            CancellationToken.None);

        await using (result.Content)
        {
            Assert.Equal("My-Backup-2026.dump", result.FileName);
            Assert.Equal(3, result.FileSize);
            Assert.Equal(
                ["users", "messages"],
                exporter.Definition?.Tables);
            Assert.Equal(
                ["messages"],
                exporter.Definition?.ExcludeDataTables);
        }
    }

    [Fact]
    public async Task ExecuteAsync_RejectsUnknownTables()
    {
        var handler = CreateHandler(
            new StubDatabaseExporter(),
            ["users"]);

        var exception = await Assert.ThrowsAsync<InvalidRequestException>(() =>
            handler.ExecuteAsync(
                new ExportDatabaseCommand(
                    UserId,
                    ExportEntireDatabase: false,
                    OutputFileName: null,
                    Tables: ["messages"],
                    ExcludeDataTables: []),
                CancellationToken.None));

        Assert.Contains("messages", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsTablesForEntireDatabaseExport()
    {
        var handler = CreateHandler(
            new StubDatabaseExporter(),
            ["users"]);

        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            handler.ExecuteAsync(
                new ExportDatabaseCommand(
                    UserId,
                    ExportEntireDatabase: true,
                    OutputFileName: null,
                    Tables: ["users"],
                    ExcludeDataTables: []),
                CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_AllowsExcludedDataForEntireDatabase()
    {
        var exporter = new StubDatabaseExporter();
        var handler = CreateHandler(exporter, ["users", "messages"]);

        var result = await handler.ExecuteAsync(
            new ExportDatabaseCommand(
                UserId,
                ExportEntireDatabase: true,
                OutputFileName: "schema-and-data",
                Tables: [],
                ExcludeDataTables: [" messages "]),
            CancellationToken.None);

        await using (result.Content)
        {
            Assert.Null(exporter.Definition?.Tables);
            Assert.Equal(
                ["messages"],
                exporter.Definition?.ExcludeDataTables);
        }
    }

    [Fact]
    public async Task ExecuteAsync_RejectsExcludedDataOutsideSelectedTables()
    {
        var handler = CreateHandler(
            new StubDatabaseExporter(),
            ["users", "messages"]);

        var exception = await Assert.ThrowsAsync<InvalidRequestException>(() =>
            handler.ExecuteAsync(
                new ExportDatabaseCommand(
                    UserId,
                    ExportEntireDatabase: false,
                    OutputFileName: null,
                    Tables: ["users"],
                    ExcludeDataTables: ["messages"]),
                CancellationToken.None));

        Assert.Contains("messages", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsUnknownExcludedDataTables()
    {
        var handler = CreateHandler(
            new StubDatabaseExporter(),
            ["users"]);

        var exception = await Assert.ThrowsAsync<InvalidRequestException>(() =>
            handler.ExecuteAsync(
                new ExportDatabaseCommand(
                    UserId,
                    ExportEntireDatabase: true,
                    OutputFileName: null,
                    Tables: [],
                    ExcludeDataTables: ["missing"]),
                CancellationToken.None));

        Assert.Contains("missing", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsNonAdminUser()
    {
        var handler = new ExportDatabaseCommandHandler(
            new StubDatabaseExporter(),
            new StubDatabaseTableReader([]),
            new StubUserRoleService(isAdmin: false));

        await Assert.ThrowsAsync<ForbiddenOperationException>(() =>
            handler.ExecuteAsync(
                new ExportDatabaseCommand(
                    UserId,
                    ExportEntireDatabase: true,
                    OutputFileName: null,
                    Tables: null,
                    ExcludeDataTables: null),
                CancellationToken.None));
    }

    [Theory]
    [InlineData("../../backup.dump", "backup.dump")]
    [InlineData("  báo cáo tháng 7.sql  ", "báo-cáo-tháng-7.dump")]
    [InlineData("backup<>:\"|?*.sql", "backup.dump")]
    [InlineData(".dump", null)]
    public void NormalizeOutputFileName_ReturnsSafeDumpName(
        string requestedName,
        string? expected)
    {
        var actual =
            ExportDatabaseCommandHandler.NormalizeOutputFileName(requestedName);

        if (expected is null)
        {
            Assert.StartsWith("chatapp-", actual, StringComparison.Ordinal);
            Assert.EndsWith(".dump", actual, StringComparison.Ordinal);
            return;
        }

        Assert.Equal(expected, actual);
    }

    private static ExportDatabaseCommandHandler CreateHandler(
        StubDatabaseExporter exporter,
        IReadOnlyCollection<string> availableTables)
    {
        return new ExportDatabaseCommandHandler(
            exporter,
            new StubDatabaseTableReader(availableTables),
            new StubUserRoleService(isAdmin: true));
    }

    private sealed class StubDatabaseExporter : IDatabaseExporter
    {
        public DatabaseExportDefinition? Definition { get; private set; }

        public Task<DatabaseExportFile> ExportAsync(
            DatabaseExportDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Definition = definition;

            return Task.FromResult(
                new DatabaseExportFile(
                    new MemoryStream([1, 2, 3]),
                    3));
        }
    }

    private sealed class StubDatabaseTableReader(
        IReadOnlyCollection<string> tables)
        : IDatabaseTableReader
    {
        public Task<List<DatabaseTableItemResult>> GetTablesAsync(
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                tables
                    .Select(static table =>
                        new DatabaseTableItemResult(table, "0 bytes", 0, 0))
                    .ToList());
        }
    }

    private sealed class StubUserRoleService(bool isAdmin) : IUserRoleService
    {
        public Task<bool> IsInRoleAsync(
            Guid userId,
            string roleName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(isAdmin);
        }
    }
}

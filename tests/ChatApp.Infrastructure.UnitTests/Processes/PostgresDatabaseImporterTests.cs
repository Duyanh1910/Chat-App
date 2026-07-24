using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Infrastructure.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatApp.Infrastructure.UnitTests.Processes;

public sealed class PostgresDatabaseImporterTests
{
    [Fact]
    public async Task ImportAsync_StagesArchiveAndRunsPgRestore()
    {
        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException(
                "The current process path is unavailable.");
        var executor = new StubCommandExecutor(executablePath);
        var importer = CreateImporter(executor);
        byte[] archiveContent = [1, 2, 3, 4];

        var result = await importer.ImportAsync(
            new DatabaseImportDefinition(
                new MemoryStream(archiveContent),
                "backup.dump",
                WipeBeforeImport: true,
                IgnoreErrors: false),
            CancellationToken.None);

        Assert.Equal("chat_app", result.DatabaseName);
        Assert.Equal(archiveContent.Length, result.BytesProcessed);
        Assert.True(result.Duration >= TimeSpan.Zero);
        Assert.Equal(executablePath, executor.PgRestoreFileName);
        Assert.Equal(archiveContent, executor.StagedArchiveContent);
        Assert.Contains("--format=custom", executor.PgRestoreArguments);
        Assert.Contains("--clean", executor.PgRestoreArguments);
        Assert.Contains("--if-exists", executor.PgRestoreArguments);
        Assert.Contains("--exit-on-error", executor.PgRestoreArguments);
        Assert.Contains(
            "--single-transaction",
            executor.PgRestoreArguments);
        Assert.Equal(
            "secret",
            executor.PgRestoreOptions?
                .EnvironmentVariables?["PGPASSWORD"]);
        Assert.Null(executor.PgRestoreOptions?.Timeout);
        Assert.DoesNotContain(
            "secret",
            executor.PgRestoreCommand,
            StringComparison.Ordinal);
        Assert.NotNull(executor.StagedArchivePath);
        Assert.False(File.Exists(executor.StagedArchivePath));
    }

    [Fact]
    public async Task ImportAsync_AllowsPgRestoreToContinueAfterErrors()
    {
        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException(
                "The current process path is unavailable.");
        var executor = new StubCommandExecutor(executablePath);
        var importer = CreateImporter(executor);

        await importer.ImportAsync(
            new DatabaseImportDefinition(
                new MemoryStream([1]),
                "backup.dump",
                WipeBeforeImport: false,
                IgnoreErrors: true),
            CancellationToken.None);

        Assert.DoesNotContain(
            "--exit-on-error",
            executor.PgRestoreArguments);
        Assert.DoesNotContain(
            "--single-transaction",
            executor.PgRestoreArguments);
        Assert.DoesNotContain("--clean", executor.PgRestoreArguments);
        Assert.DoesNotContain("--if-exists", executor.PgRestoreArguments);
    }

    [Fact]
    public async Task ImportAsync_ReportsPgRestoreFailureAndDeletesArchive()
    {
        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException(
                "The current process path is unavailable.");
        var executor = new StubCommandExecutor(
            executablePath,
            restoreExitCode: 1,
            restoreError: "restore failed");
        var importer = CreateImporter(executor);

        var exception = await Assert.ThrowsAsync<DatabaseImportException>(() =>
            importer.ImportAsync(
                new DatabaseImportDefinition(
                    new MemoryStream([1, 2, 3]),
                    "backup.dump",
                    WipeBeforeImport: false,
                    IgnoreErrors: false),
                CancellationToken.None));

        Assert.Equal(
            "The database import process failed.",
            exception.Message);
        Assert.Equal(
            $"pg_restore exited with code 1.{Environment.NewLine}" +
            $"{Environment.NewLine}restore failed",
            exception.DiagnosticDetails);
        Assert.DoesNotContain(
            "secret",
            exception.DiagnosticDetails,
            StringComparison.Ordinal);
        Assert.NotNull(executor.StagedArchivePath);
        Assert.False(File.Exists(executor.StagedArchivePath));
    }

    [Fact]
    public async Task ImportAsync_ReportsMissingPgRestore()
    {
        var executor = new StubCommandExecutor(pgRestorePath: string.Empty);
        var importer = CreateImporter(executor);

        var exception = await Assert.ThrowsAsync<DatabaseImportException>(() =>
            importer.ImportAsync(
                new DatabaseImportDefinition(
                    new MemoryStream([1]),
                    "backup.dump",
                    WipeBeforeImport: false,
                    IgnoreErrors: false),
                CancellationToken.None));

        Assert.Equal(
            "pg_restore was not found on the server PATH.",
            exception.Message);
    }

    [Fact]
    public async Task ImportAsync_RejectsEmptyArchive()
    {
        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException(
                "The current process path is unavailable.");
        var executor = new StubCommandExecutor(executablePath);
        var importer = CreateImporter(executor);

        var exception = await Assert.ThrowsAsync<DatabaseImportException>(() =>
            importer.ImportAsync(
                new DatabaseImportDefinition(
                    new MemoryStream(),
                    "backup.dump",
                    WipeBeforeImport: false,
                    IgnoreErrors: false),
                CancellationToken.None));

        Assert.Equal(
            "The database import file is empty.",
            exception.Message);
        Assert.Null(executor.PgRestoreFileName);
    }

    private static PostgresDatabaseImporter CreateImporter(
        ICommandExecutor executor)
    {
        return new PostgresDatabaseImporter(
            executor,
            NullLogger<PostgresDatabaseImporter>.Instance,
            "Host=localhost;Port=5432;Database=chat_app;" +
            "Username=postgres;Password=secret;SSL Mode=Disable");
    }

    private sealed class StubCommandExecutor(
        string pgRestorePath,
        int restoreExitCode = 0,
        string restoreError = "")
        : ICommandExecutor
    {
        public string? PgRestoreFileName { get; private set; }

        public string PgRestoreCommand { get; private set; } = string.Empty;

        public IReadOnlyCollection<string> PgRestoreArguments
        {
            get;
            private set;
        } = [];

        public CommandExecutionOptions? PgRestoreOptions { get; private set; }

        public string? StagedArchivePath { get; private set; }

        public byte[] StagedArchiveContent { get; private set; } = [];

        public async Task<CommandExecutorResult<string>> ExecuteAsync(
            string fileName,
            string? workingDirectory,
            string command,
            IReadOnlyCollection<string> arguments,
            CommandExecutionOptions? options = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (arguments.Count == 1 &&
                arguments.Single() == "pg_restore")
            {
                return new CommandExecutorResult<string>(
                    command,
                    string.IsNullOrEmpty(pgRestorePath) ? 1 : 0,
                    pgRestorePath,
                    string.IsNullOrEmpty(pgRestorePath)
                        ? "pg_restore not found"
                        : string.Empty);
            }

            PgRestoreFileName = fileName;
            PgRestoreCommand = command;
            PgRestoreArguments = arguments;
            PgRestoreOptions = options;
            StagedArchivePath = arguments.Last();
            StagedArchiveContent = await File.ReadAllBytesAsync(
                StagedArchivePath,
                ct);

            return new CommandExecutorResult<string>(
                command,
                restoreExitCode,
                string.Empty,
                restoreError);
        }

        public Task<CommandExecutorResult<byte[]>> ExecuteBinaryAsync(
            string fileName,
            string? workingDirectory,
            string command,
            IReadOnlyCollection<string> arguments,
            CommandExecutionOptions? options = null,
            CancellationToken ct = default)
        {
            throw new NotSupportedException();
        }

        public Task<CommandExecutorResult<CommandStreamOutput>>
            ExecuteToStreamAsync(
                string fileName,
                string? workingDirectory,
                string command,
                IReadOnlyCollection<string> arguments,
                Stream standardOutput,
                CommandExecutionOptions? options = null,
                CancellationToken ct = default)
        {
            throw new NotSupportedException();
        }
    }
}

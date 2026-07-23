using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Infrastructure.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatApp.Infrastructure.UnitTests.Processes;

public sealed class PostgresDatabaseExporterTests
{
    [Fact]
    public async Task ExportAsync_LocatesPgDumpAndStreamsCustomFormat()
    {
        var executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException(
                "The current process path is unavailable.");
        var executor = new StubCommandExecutor(executablePath);
        var exporter = new PostgresDatabaseExporter(
            executor,
            NullLogger<PostgresDatabaseExporter>.Instance,
            "Host=localhost;Port=5432;Database=chat_app;" +
            "Username=postgres;Password=secret;SSL Mode=Disable",
            TimeSpan.FromMinutes(10));

        var result = await exporter.ExportAsync(
            new DatabaseExportDefinition(
                Tables: ["users"],
                ExcludeDataTables: ["audit_logs"]),
            CancellationToken.None);

        await using (result.Content)
        {
            Assert.Equal(3, result.FileSize);
            Assert.Equal([1, 2, 3], await ReadAllBytesAsync(result.Content));
        }

        Assert.Equal(
            OperatingSystem.IsWindows() ? "where.exe" : "which",
            executor.LocatorFileName);
        Assert.Equal(executablePath, executor.PgDumpFileName);
        Assert.Contains("--format=custom", executor.PgDumpArguments);
        Assert.Contains("--strict-names", executor.PgDumpArguments);
        Assert.Contains("\"public\".\"users\"", executor.PgDumpArguments);
        var excludeDataArgumentIndex = executor.PgDumpArguments
            .ToList()
            .IndexOf("--exclude-table-data");
        Assert.True(excludeDataArgumentIndex >= 0);
        Assert.Equal(
            "\"public\".\"audit_logs\"",
            executor.PgDumpArguments.ElementAt(
                excludeDataArgumentIndex + 1));
        Assert.Equal(
            "secret",
            executor.PgDumpOptions?.EnvironmentVariables?["PGPASSWORD"]);
        Assert.Equal(
            TimeSpan.FromMinutes(10),
            executor.PgDumpOptions?.Timeout);
        Assert.DoesNotContain(
            "secret",
            executor.PgDumpCommand,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportAsync_ReportsMissingPgDump()
    {
        var executor = new StubCommandExecutor(pgDumpPath: string.Empty);
        var exporter = new PostgresDatabaseExporter(
            executor,
            NullLogger<PostgresDatabaseExporter>.Instance,
            "Host=localhost;Database=chat_app;Username=postgres",
            TimeSpan.FromMinutes(10));

        var exception = await Assert.ThrowsAsync<DatabaseExportException>(() =>
            exporter.ExportAsync(
                new DatabaseExportDefinition(
                    Tables: null,
                    ExcludeDataTables: []),
                CancellationToken.None));

        Assert.Equal(
            "pg_dump was not found on the server PATH.",
            exception.Message);
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream content)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private sealed class StubCommandExecutor(string pgDumpPath)
        : ICommandExecutor
    {
        public string? LocatorFileName { get; private set; }

        public string? PgDumpFileName { get; private set; }

        public string PgDumpCommand { get; private set; } = string.Empty;

        public IReadOnlyCollection<string> PgDumpArguments { get; private set; } =
            [];

        public CommandExecutionOptions? PgDumpOptions { get; private set; }

        public Task<CommandExecutorResult<string>> ExecuteAsync(
            string fileName,
            string? workingDirectory,
            string command,
            IReadOnlyCollection<string> arguments,
            CommandExecutionOptions? options = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            LocatorFileName = fileName;

            return Task.FromResult(
                new CommandExecutorResult<string>(
                    command,
                    string.IsNullOrEmpty(pgDumpPath) ? 1 : 0,
                    pgDumpPath,
                    string.IsNullOrEmpty(pgDumpPath)
                        ? "pg_dump not found"
                        : string.Empty));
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

        public async Task<CommandExecutorResult<CommandStreamOutput>>
            ExecuteToStreamAsync(
                string fileName,
                string? workingDirectory,
                string command,
                IReadOnlyCollection<string> arguments,
                Stream standardOutput,
                CommandExecutionOptions? options = null,
                CancellationToken ct = default)
        {
            PgDumpFileName = fileName;
            PgDumpCommand = command;
            PgDumpArguments = arguments;
            PgDumpOptions = options;

            byte[] output = [1, 2, 3];
            await standardOutput.WriteAsync(output, ct);

            return new CommandExecutorResult<CommandStreamOutput>(
                command,
                0,
                new CommandStreamOutput(output.Length),
                string.Empty);
        }
    }
}

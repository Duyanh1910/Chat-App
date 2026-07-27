using System.ComponentModel;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChatApp.Infrastructure.Processes;

public sealed partial class PostgresDatabaseExporter : IDatabaseExporter
{
    private readonly ICommandExecutor _executor;
    private readonly ILogger<PostgresDatabaseExporter> _logger;
    private readonly PostgresProcessContext _postgres;

    public PostgresDatabaseExporter(
        ICommandExecutor executor,
        ILogger<PostgresDatabaseExporter> logger,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        _executor = executor;
        _logger = logger;
        _postgres = new PostgresProcessContext(executor, connectionString);
    }

    public async Task<DatabaseExportFile> ExportAsync(
        DatabaseExportDefinition definition,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);

        FileStream? output = null;

        try
        {
            var pgDumpPath = await LocatePgDumpAsync(cancellationToken);
            var arguments = BuildArguments(definition);
            var environment = _postgres.CreateEnvironmentVariables();
            var tempFilePath = Path.Combine(
                Path.GetTempPath(),
                $"chatapp-{Guid.NewGuid():N}.dump");

            output = new FileStream(
                tempFilePath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.Read | FileShare.Delete,
                bufferSize: 81_920,
                FileOptions.Asynchronous |
                FileOptions.SequentialScan |
                FileOptions.DeleteOnClose);

            var result = await _executor.ExecuteToStreamAsync(
                pgDumpPath,
                workingDirectory: null,
                command: "pg_dump --format=custom [connection redacted]",
                arguments,
                output,
                new CommandExecutionOptions(environment),
                cancellationToken);

            if (result.ExitCode != 0)
            {
                LogPgDumpFailure(
                    _logger,
                    result.ExitCode,
                    result.StandardError);
                throw new DatabaseExportException(
                    "The database export process failed.");
            }

            if (!string.IsNullOrWhiteSpace(result.StandardError))
            {
                LogPgDumpWarning(_logger, result.StandardError);
            }

            await output.FlushAsync(cancellationToken);
            output.Position = 0;

            var exportedFile = new DatabaseExportFile(
                output,
                result.Output.BytesWritten);
            output = null;
            return exportedFile;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DatabaseExportException)
        {
            throw;
        }
        catch (Win32Exception exception)
        {
            LogPgDumpStartFailure(_logger, exception);
            throw new DatabaseExportException(
                "The pg_dump executable could not be started.",
                exception);
        }
        catch (IOException exception)
        {
            LogPgDumpIoFailure(_logger, exception);
            throw new DatabaseExportException(
                "The database export file could not be created.",
                exception);
        }
        finally
        {
            if (output is not null)
            {
                await output.DisposeAsync();
            }
        }
    }

    private async Task<string> LocatePgDumpAsync(
        CancellationToken cancellationToken)
    {
        PostgresExecutableLookup lookup;

        try
        {
            lookup = await _postgres.LocateExecutableAsync(
                "pg_dump",
                cancellationToken);
        }
        catch (TimeoutException exception)
        {
            LogPgDumpLocatorTimeout(_logger);
            throw new DatabaseExportException(
                "Locating pg_dump on the server timed out.",
                exception);
        }

        if (lookup.ExecutablePath is null)
        {
            LogPgDumpNotFound(
                _logger,
                lookup.LocatorCommand,
                lookup.StandardError);
            throw new DatabaseExportException(
                "pg_dump was not found on the server PATH.");
        }

        return lookup.ExecutablePath;
    }

    private List<string> BuildArguments(
        DatabaseExportDefinition definition)
    {
        List<string> arguments =
        [
            "--format=custom",
            "--no-owner",
            "--no-privileges"
        ];
        arguments.AddRange(_postgres.CreateConnectionArguments());

        if (definition.Tables is not null)
        {
            arguments.Add("--strict-names");

            foreach (var table in definition.Tables)
            {
                arguments.Add("--table");
                arguments.Add(QualifyPublicTablePattern(table));
            }
        }

        foreach (var table in definition.ExcludeDataTables)
        {
            arguments.Add("--exclude-table-data");
            arguments.Add(QualifyPublicTablePattern(table));
        }

        return arguments;
    }

    private static string QualifyPublicTablePattern(string table)
    {
        return $"{QuotePatternIdentifier("public")}." +
               $"{QuotePatternIdentifier(table)}";
    }

    private static string QuotePatternIdentifier(string identifier)
    {
        return $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    [LoggerMessage(
        EventId = 1300,
        Level = LogLevel.Error,
        Message = "pg_dump failed with exit code {ExitCode}: {StandardError}")]
    private static partial void LogPgDumpFailure(
        ILogger logger,
        int exitCode,
        string standardError);

    [LoggerMessage(
        EventId = 1301,
        Level = LogLevel.Warning,
        Message = "pg_dump completed with diagnostic output: {StandardError}")]
    private static partial void LogPgDumpWarning(
        ILogger logger,
        string standardError);

    [LoggerMessage(
        EventId = 1302,
        Level = LogLevel.Error,
        Message = "Locating pg_dump on the server PATH timed out.")]
    private static partial void LogPgDumpLocatorTimeout(ILogger logger);

    [LoggerMessage(
        EventId = 1303,
        Level = LogLevel.Error,
        Message = "Could not start the pg_dump process.")]
    private static partial void LogPgDumpStartFailure(
        ILogger logger,
        Exception exception);

    [LoggerMessage(
        EventId = 1304,
        Level = LogLevel.Error,
        Message = "Could not create or write the temporary database export file.")]
    private static partial void LogPgDumpIoFailure(
        ILogger logger,
        Exception exception);

    [LoggerMessage(
        EventId = 1305,
        Level = LogLevel.Error,
        Message = "{LocatorCommand} did not find pg_dump: {StandardError}")]
    private static partial void LogPgDumpNotFound(
        ILogger logger,
        string locatorCommand,
        string standardError);
}

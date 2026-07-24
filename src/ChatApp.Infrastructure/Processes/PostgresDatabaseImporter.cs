using System.ComponentModel;
using System.Diagnostics;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChatApp.Infrastructure.Processes;

public sealed partial class PostgresDatabaseImporter : IDatabaseImporter
{
    private const int FileBufferSize = 81_920;

    private readonly ICommandExecutor _executor;
    private readonly ILogger<PostgresDatabaseImporter> _logger;
    private readonly PostgresProcessContext _postgres;

    public PostgresDatabaseImporter(
        ICommandExecutor executor,
        ILogger<PostgresDatabaseImporter> logger,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        _executor = executor;
        _logger = logger;
        _postgres = new PostgresProcessContext(executor, connectionString);
    }

    public async Task<DatabaseImportOutcome> ImportAsync(
        DatabaseImportDefinition definition,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(definition.Content);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.FileName);

        if (!definition.Content.CanRead)
        {
            throw new ArgumentException(
                "The database import stream must be readable.",
                nameof(definition));
        }

        string? archivePath = null;

        try
        {
            var pgRestorePath = await LocatePgRestoreAsync(cancellationToken);
            archivePath = CreateTemporaryArchivePath();
            var bytesProcessed = await StageArchiveAsync(
                definition.Content,
                archivePath,
                cancellationToken);

            if (bytesProcessed == 0)
            {
                throw new DatabaseImportException(
                    "The database import file is empty.");
            }

            var arguments = BuildArguments(definition, archivePath);
            var startedAt = Stopwatch.GetTimestamp();
            var result = await _executor.ExecuteAsync(
                pgRestorePath,
                workingDirectory: null,
                command:
                    "pg_restore --format=custom [connection and archive redacted]",
                arguments,
                new CommandExecutionOptions(
                    _postgres.CreateEnvironmentVariables()),
                cancellationToken);
            var duration = Stopwatch.GetElapsedTime(startedAt);

            if (result.ExitCode != 0)
            {
                LogPgRestoreFailure(
                    _logger,
                    result.ExitCode,
                    result.StandardError);
                throw new DatabaseImportException(
                    "The database import process failed.",
                    diagnosticDetails: CreateDiagnosticDetails(
                        $"pg_restore exited with code {result.ExitCode}.",
                        result.StandardError));
            }

            if (!string.IsNullOrWhiteSpace(result.StandardError))
            {
                LogPgRestoreWarning(_logger, result.StandardError);
            }

            return new DatabaseImportOutcome(
                _postgres.DatabaseName,
                bytesProcessed,
                duration);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DatabaseImportException)
        {
            throw;
        }
        catch (Win32Exception exception)
        {
            LogPgRestoreStartFailure(_logger, exception);
            throw new DatabaseImportException(
                "The pg_restore executable could not be started.",
                exception,
                CreateDiagnosticDetails(
                    "Could not start pg_restore.",
                    exception.Message));
        }
        catch (IOException exception)
        {
            LogImportFileIoFailure(_logger, exception);
            throw new DatabaseImportException(
                "The database import file could not be read or staged.",
                exception,
                CreateDiagnosticDetails(
                    "Could not read or stage the database import file.",
                    exception.Message));
        }
        catch (UnauthorizedAccessException exception)
        {
            LogImportFileIoFailure(_logger, exception);
            throw new DatabaseImportException(
                "The database import file could not be read or staged.",
                exception,
                CreateDiagnosticDetails(
                    "Could not read or stage the database import file.",
                    exception.Message));
        }
        finally
        {
            DeleteTemporaryArchive(archivePath);
        }
    }

    private async Task<string> LocatePgRestoreAsync(
        CancellationToken cancellationToken)
    {
        PostgresExecutableLookup lookup;

        try
        {
            lookup = await _postgres.LocateExecutableAsync(
                "pg_restore",
                cancellationToken);
        }
        catch (TimeoutException exception)
        {
            LogPgRestoreLocatorTimeout(_logger);
            throw new DatabaseImportException(
                "Locating pg_restore on the server timed out.",
                exception,
                CreateDiagnosticDetails(
                    "Locating pg_restore timed out.",
                    exception.Message));
        }

        if (lookup.ExecutablePath is null)
        {
            LogPgRestoreNotFound(
                _logger,
                lookup.LocatorCommand,
                lookup.StandardError);
            throw new DatabaseImportException(
                "pg_restore was not found on the server PATH.",
                diagnosticDetails: CreateDiagnosticDetails(
                    lookup.LocatorCommand,
                    lookup.StandardError));
        }

        return lookup.ExecutablePath;
    }

    private List<string> BuildArguments(
        DatabaseImportDefinition definition,
        string archivePath)
    {
        List<string> arguments =
        [
            "--format=custom",
            "--no-owner",
            "--no-privileges"
        ];
        arguments.AddRange(_postgres.CreateConnectionArguments());

        if (definition.WipeBeforeImport)
        {
            arguments.Add("--clean");
            arguments.Add("--if-exists");
        }

        if (!definition.IgnoreErrors)
        {
            arguments.Add("--exit-on-error");
            arguments.Add("--single-transaction");
        }

        arguments.Add(archivePath);
        return arguments;
    }

    private static string CreateDiagnosticDetails(
        string summary,
        string? details)
    {
        return string.IsNullOrWhiteSpace(details)
            ? summary
            : $"{summary}{Environment.NewLine}{Environment.NewLine}{details.Trim()}";
    }

    private static string CreateTemporaryArchivePath()
    {
        return Path.Combine(
            Path.GetTempPath(),
            $"chatapp-import-{Guid.NewGuid():N}.dump");
    }

    private static async Task<long> StageArchiveAsync(
        Stream content,
        string archivePath,
        CancellationToken cancellationToken)
    {
        await using var archive = new FileStream(
            archivePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read,
            FileBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        await content.CopyToAsync(archive, cancellationToken);
        await archive.FlushAsync(cancellationToken);
        return archive.Length;
    }

    private void DeleteTemporaryArchive(string? archivePath)
    {
        if (archivePath is null)
        {
            return;
        }

        try
        {
            File.Delete(archivePath);
        }
        catch (IOException exception)
        {
            LogTempFileCleanupFailure(_logger, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogTempFileCleanupFailure(_logger, exception);
        }
    }

    [LoggerMessage(
        EventId = 1310,
        Level = LogLevel.Error,
        Message = "pg_restore failed with exit code {ExitCode}: {StandardError}")]
    private static partial void LogPgRestoreFailure(
        ILogger logger,
        int exitCode,
        string standardError);

    [LoggerMessage(
        EventId = 1311,
        Level = LogLevel.Warning,
        Message = "pg_restore completed with diagnostic output: {StandardError}")]
    private static partial void LogPgRestoreWarning(
        ILogger logger,
        string standardError);

    [LoggerMessage(
        EventId = 1312,
        Level = LogLevel.Error,
        Message = "Locating pg_restore on the server PATH timed out.")]
    private static partial void LogPgRestoreLocatorTimeout(ILogger logger);

    [LoggerMessage(
        EventId = 1313,
        Level = LogLevel.Error,
        Message = "Could not start the pg_restore process.")]
    private static partial void LogPgRestoreStartFailure(
        ILogger logger,
        Exception exception);

    [LoggerMessage(
        EventId = 1314,
        Level = LogLevel.Error,
        Message = "Could not read or stage the database import file.")]
    private static partial void LogImportFileIoFailure(
        ILogger logger,
        Exception exception);

    [LoggerMessage(
        EventId = 1315,
        Level = LogLevel.Error,
        Message = "{LocatorCommand} did not find pg_restore: {StandardError}")]
    private static partial void LogPgRestoreNotFound(
        ILogger logger,
        string locatorCommand,
        string standardError);

    [LoggerMessage(
        EventId = 1316,
        Level = LogLevel.Warning,
        Message = "Could not delete the temporary database import file.")]
    private static partial void LogTempFileCleanupFailure(
        ILogger logger,
        Exception exception);
}

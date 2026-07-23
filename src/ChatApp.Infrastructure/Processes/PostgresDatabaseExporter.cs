using System.ComponentModel;
using System.Globalization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ChatApp.Infrastructure.Processes;

public sealed partial class PostgresDatabaseExporter : IDatabaseExporter
{
    private static readonly TimeSpan LocatorTimeout = TimeSpan.FromSeconds(5);

    private readonly ICommandExecutor _executor;
    private readonly ILogger<PostgresDatabaseExporter> _logger;
    private readonly NpgsqlConnectionStringBuilder _connection;
    private readonly TimeSpan _exportTimeout;
    private readonly string _host;
    private readonly string _username;
    private readonly string _database;

    public PostgresDatabaseExporter(
        ICommandExecutor executor,
        ILogger<PostgresDatabaseExporter> logger,
        string connectionString,
        TimeSpan exportTimeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        if (exportTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(exportTimeout),
                "Database export timeout must be greater than zero.");
        }

        _executor = executor;
        _logger = logger;
        _connection = new NpgsqlConnectionStringBuilder(connectionString);
        _exportTimeout = exportTimeout;
        _host = RequireConnectionValue(_connection.Host, "Host");
        _username = RequireConnectionValue(_connection.Username, "Username");
        _database = RequireConnectionValue(_connection.Database, "Database");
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
            var environment = BuildEnvironmentVariables();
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
                new CommandExecutionOptions(
                    environment,
                    _exportTimeout),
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
        catch (TimeoutException exception)
        {
            LogPgDumpTimeout(_logger, _exportTimeout);
            throw new DatabaseExportException(
                "The database export timed out.",
                exception);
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
        var locator = OperatingSystem.IsWindows()
            ? "where.exe"
            : "which";
        var displayCommand = OperatingSystem.IsWindows()
            ? "where pg_dump"
            : "which pg_dump";

        var result = await _executor.ExecuteAsync(
            locator,
            workingDirectory: null,
            displayCommand,
            ["pg_dump"],
            new CommandExecutionOptions(Timeout: LocatorTimeout),
            cancellationToken);

        var pgDumpPath = result.Output
            .Split(
                ['\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .FirstOrDefault(File.Exists);

        if (result.ExitCode != 0 || pgDumpPath is null)
        {
            LogPgDumpNotFound(
                _logger,
                displayCommand,
                result.StandardError);
            throw new DatabaseExportException(
                "pg_dump was not found on the server PATH.");
        }

        return pgDumpPath;
    }

    private List<string> BuildArguments(
        DatabaseExportDefinition definition)
    {
        List<string> arguments =
        [
            "--format=custom",
            "--no-owner",
            "--no-privileges",
            "--no-password",
            "--host",
            _host,
            "--port",
            _connection.Port.ToString(CultureInfo.InvariantCulture),
            "--username",
            _username,
            "--dbname",
            _database
        ];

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

    private Dictionary<string, string?> BuildEnvironmentVariables()
    {
        var environment = new Dictionary<string, string?>(
            StringComparer.Ordinal)
        {
            ["PGSSLMODE"] = _connection.SslMode switch
            {
                SslMode.Disable => "disable",
                SslMode.Allow => "allow",
                SslMode.Prefer => "prefer",
                SslMode.Require => "require",
                SslMode.VerifyCA => "verify-ca",
                SslMode.VerifyFull => "verify-full",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(_connection.SslMode),
                    _connection.SslMode,
                    "Unsupported PostgreSQL SSL mode.")
            }
        };

        if (!string.IsNullOrEmpty(_connection.Password))
        {
            environment["PGPASSWORD"] = _connection.Password;
        }

        if (!string.IsNullOrEmpty(_connection.RootCertificate))
        {
            environment["PGSSLROOTCERT"] = _connection.RootCertificate;
        }

        return environment;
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

    private static string RequireConnectionValue(
        string? value,
        string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"The PostgreSQL connection string must contain {name}.");
        }

        return value;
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
        Message = "Database export exceeded the configured timeout of {Timeout}.")]
    private static partial void LogPgDumpTimeout(
        ILogger logger,
        TimeSpan timeout);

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

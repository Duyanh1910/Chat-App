using System.Globalization;
using ChatApp.Application.Common.Interfaces;
using Npgsql;

namespace ChatApp.Infrastructure.Processes;

internal sealed class PostgresProcessContext
{
    private static readonly TimeSpan LocatorTimeout = TimeSpan.FromSeconds(5);

    private readonly ICommandExecutor _executor;
    private readonly NpgsqlConnectionStringBuilder _connection;
    private readonly string _host;
    private readonly string _username;

    public PostgresProcessContext(
        ICommandExecutor executor,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        _executor = executor;
        _connection = new NpgsqlConnectionStringBuilder(connectionString);
        _host = RequireConnectionValue(_connection.Host, "Host");
        _username = RequireConnectionValue(_connection.Username, "Username");
        DatabaseName = RequireConnectionValue(
            _connection.Database,
            "Database");
    }

    public string DatabaseName { get; }

    public async Task<PostgresExecutableLookup> LocateExecutableAsync(
        string executableName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executableName);

        var locator = OperatingSystem.IsWindows()
            ? "where.exe"
            : "which";
        var locatorCommand = OperatingSystem.IsWindows()
            ? $"where {executableName}"
            : $"which {executableName}";

        var result = await _executor.ExecuteAsync(
            locator,
            workingDirectory: null,
            locatorCommand,
            [executableName],
            new CommandExecutionOptions(Timeout: LocatorTimeout),
            cancellationToken);

        var executablePath = result.ExitCode == 0
            ? result.Output
                .Split(
                    ['\r', '\n'],
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .FirstOrDefault(File.Exists)
            : null;

        return new PostgresExecutableLookup(
            executablePath,
            locatorCommand,
            result.StandardError);
    }

    public List<string> CreateConnectionArguments()
    {
        return
        [
            "--no-password",
            "--host",
            _host,
            "--port",
            _connection.Port.ToString(CultureInfo.InvariantCulture),
            "--username",
            _username,
            "--dbname",
            DatabaseName
        ];
    }

    public IReadOnlyDictionary<string, string?>
        CreateEnvironmentVariables()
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
}

internal sealed record PostgresExecutableLookup(
    string? ExecutablePath,
    string LocatorCommand,
    string StandardError);

namespace ChatApp.Application.Common.Interfaces;

public interface ICommandExecutor
{
    /// <summary>
    /// Executes a command and decodes its standard output as text.
    /// </summary>
    Task<CommandExecutorResult<string>> ExecuteAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default);

    /// <summary>
    /// Executes a command and captures its standard output without decoding it.
    /// Use this for small binary outputs.
    /// </summary>
    Task<CommandExecutorResult<byte[]>> ExecuteBinaryAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default);

    /// <summary>
    /// Executes a command and copies its standard output to a caller-owned stream.
    /// The stream is not flushed or disposed by the executor.
    /// </summary>
    Task<CommandExecutorResult<CommandStreamOutput>> ExecuteToStreamAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        Stream standardOutput,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default);
}

public sealed record CommandExecutionOptions(
    IReadOnlyDictionary<string, string?>? EnvironmentVariables = null,
    TimeSpan? Timeout = null);

public sealed record CommandExecutorResult<TOutput>(
    string Command,
    int ExitCode,
    TOutput Output,
    string StandardError);

public sealed record CommandStreamOutput(long BytesWritten);

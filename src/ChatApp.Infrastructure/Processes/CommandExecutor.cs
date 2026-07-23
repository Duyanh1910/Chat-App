using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using ChatApp.Application.Common.Interfaces;

namespace ChatApp.Infrastructure.Processes;

public sealed class CommandExecutor : ICommandExecutor
{
    public Task<CommandExecutorResult<string>> ExecuteAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default)
    {
        return ExecuteCoreAsync(
            fileName,
            workingDirectory,
            command,
            arguments,
            static (process, cancellationToken) =>
                process.StandardOutput.ReadToEndAsync(cancellationToken),
            options,
            ct);
    }

    public Task<CommandExecutorResult<byte[]>> ExecuteBinaryAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default)
    {
        return ExecuteCoreAsync(
            fileName,
            workingDirectory,
            command,
            arguments,
            static async (process, cancellationToken) =>
            {
                using var output = new MemoryStream();
                await process.StandardOutput.BaseStream.CopyToAsync(
                    output,
                    cancellationToken);
                return output.ToArray();
            },
            options,
            ct);
    }

    public Task<CommandExecutorResult<CommandStreamOutput>> ExecuteToStreamAsync(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        Stream standardOutput,
        CommandExecutionOptions? options = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(standardOutput);

        if (!standardOutput.CanWrite)
        {
            throw new ArgumentException(
                "The standard output stream must be writable.",
                nameof(standardOutput));
        }

        return ExecuteCoreAsync(
            fileName,
            workingDirectory,
            command,
            arguments,
            (process, cancellationToken) =>
                CopyToStreamAsync(
                    process.StandardOutput.BaseStream,
                    standardOutput,
                    cancellationToken),
            options,
            ct);
    }

    private static async Task<CommandExecutorResult<TOutput>> ExecuteCoreAsync<TOutput>(
        string fileName,
        string? workingDirectory,
        string command,
        IReadOnlyCollection<string> arguments,
        Func<Process, CancellationToken, Task<TOutput>> readStandardOutput,
        CommandExecutionOptions? options,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        ArgumentNullException.ThrowIfNull(arguments);

        if (options?.Timeout is { } timeout && timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "Command timeout must be greater than zero.");
        }

        using var timeoutSource = options?.Timeout is { } commandTimeout
            ? new CancellationTokenSource(commandTimeout)
            : null;
        using var linkedSource = timeoutSource is null
            ? null
            : CancellationTokenSource.CreateLinkedTokenSource(
                ct,
                timeoutSource.Token);
        var effectiveToken = linkedSource?.Token ?? ct;

        effectiveToken.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        if (options?.EnvironmentVariables is not null)
        {
            foreach (var (name, value) in options.EnvironmentVariables)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(name);

                if (value is null)
                {
                    startInfo.Environment.Remove(name);
                }
                else
                {
                    startInfo.Environment[name] = value;
                }
            }
        }

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process
        {
            StartInfo = startInfo
        };

        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException(
                    $"Cannot run command: {fileName}");
            }

            using var cancellationRegistration = effectiveToken.Register(
                static state => TryTerminate((Process)state!),
                process);

            var outputTask = readStandardOutput(process, effectiveToken);
            var errorTask = process.StandardError.ReadToEndAsync(effectiveToken);
            var exitTask = process.WaitForExitAsync(effectiveToken);

            await WaitForCompletionAsync(
                process,
                outputTask,
                errorTask,
                exitTask);

            return new CommandExecutorResult<TOutput>(
                command,
                process.ExitCode,
                await outputTask,
                await errorTask);
        }
        catch (OperationCanceledException exception)
            when (timeoutSource?.IsCancellationRequested == true &&
                  !ct.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Command '{command}' exceeded its configured timeout.",
                exception);
        }
    }

    private static async Task<CommandStreamOutput> CopyToStreamAsync(
        Stream source,
        Stream destination,
        CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        long bytesWritten = 0;

        try
        {
            int bytesRead;
            while ((bytesRead = await source.ReadAsync(
                       buffer.AsMemory(0, buffer.Length),
                       ct)) > 0)
            {
                await destination.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    ct);
                bytesWritten += bytesRead;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return new CommandStreamOutput(bytesWritten);
    }

    private static async Task WaitForCompletionAsync(
        Process process,
        params IReadOnlyCollection<Task> tasks)
    {
        var remainingTasks = tasks.ToList();

        while (remainingTasks.Count > 0)
        {
            var completedTask = await Task.WhenAny(remainingTasks);
            remainingTasks.Remove(completedTask);

            if (completedTask.IsCompletedSuccessfully)
            {
                continue;
            }

            TryTerminate(process);

            try
            {
                await Task.WhenAll(remainingTasks);
            }
            catch
            {
                // Preserve the exception from the task that failed first.
            }

            await completedTask;
        }
    }

    private static void TryTerminate(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process has not started or has already exited.
        }
        catch (Win32Exception)
        {
            // The process cannot be terminated by the current user.
        }
        catch (NotSupportedException)
        {
            // Killing an entire process tree is not supported on this platform.
        }
    }
}

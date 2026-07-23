using System.Text;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Infrastructure.Processes;

namespace ChatApp.Infrastructure.UnitTests.Processes;

public sealed class CommandExecutorTests
{
    [Fact]
    public async Task ExecuteAsync_CapturesTextOutput()
    {
        var executor = new CommandExecutor();

        var result = await executor.ExecuteAsync(
            "/usr/bin/printf",
            workingDirectory: null,
            command: "printf hello",
            ["hello"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("hello", result.Output);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public async Task ExecuteBinaryAsync_PreservesBinaryOutput()
    {
        var executor = new CommandExecutor();

        var result = await executor.ExecuteBinaryAsync(
            "/usr/bin/printf",
            workingDirectory: null,
            command: "printf binary",
            ["A\\0B"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([65, 0, 66], result.Output);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public async Task ExecuteToStreamAsync_CopiesOutputToCallerOwnedStream()
    {
        var executor = new CommandExecutor();
        await using var output = new MemoryStream();

        var result = await executor.ExecuteToStreamAsync(
            "/usr/bin/printf",
            workingDirectory: null,
            command: "printf streamed",
            ["streamed"],
            output);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(new CommandStreamOutput(8), result.Output);
        Assert.Equal("streamed", Encoding.UTF8.GetString(output.ToArray()));
        Assert.True(output.CanWrite);
    }

    [Fact]
    public async Task ExecuteAsync_AppliesEnvironmentVariables()
    {
        var executor = new CommandExecutor();

        var result = await executor.ExecuteAsync(
            "/usr/bin/printenv",
            workingDirectory: null,
            command: "printenv CHATAPP_COMMAND_EXECUTOR_TEST",
            ["CHATAPP_COMMAND_EXECUTOR_TEST"],
            options: new CommandExecutionOptions(
                new Dictionary<string, string?>
                {
                    ["CHATAPP_COMMAND_EXECUTOR_TEST"] = "configured-value"
                }));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
            "configured-value",
            result.Output.TrimEnd('\r', '\n'));
    }

    [Fact]
    public async Task ExecuteAsync_StopsProcessWhenTimeoutExpires()
    {
        var executor = new CommandExecutor();

        await Assert.ThrowsAsync<TimeoutException>(() =>
            executor.ExecuteAsync(
                "/usr/bin/sleep",
                workingDirectory: null,
                command: "sleep",
                ["5"],
                options: new CommandExecutionOptions(
                    Timeout: TimeSpan.FromMilliseconds(100))));
    }
}

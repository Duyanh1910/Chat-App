using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using ChatApp.Application.Common.Options;
using ChatApp.Application.Common.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatApp.Application.UnitTests;

public sealed class EmailSenderServiceTests
{
    [Fact]
    public async Task SendAsync_WhenMessageCannotBePrepared_LogsAndWrapsTheFailure()
    {
        var logger = new RecordingLogger<EmailSenderService>();
        var service = new EmailSenderService(
            logger,
            Options.Create(new MailOptions
            {
                Host = "smtp.example.com",
                Port = 587,
                Username = "sender@example.com",
                Password = "not-used",
                FromEmail = "sender@example.com",
                FromName = "ChatApp"
            }));
        var message = new EmailMessage(
            "invalid@@example.com",
            "Test",
            "<p>Test</p>");

        var exception = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => service.SendAsync(message));

        Assert.NotNull(exception.InnerException);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal(1101, entry.EventId.Id);
        Assert.Contains("example.com", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(message.RecipientEmail, entry.Message, StringComparison.Ordinal);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull => NoopScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, eventId, formatter(state, exception)));
        }
    }

    private sealed record LogEntry(LogLevel Level, EventId EventId, string Message);

    private sealed class NoopScope : IDisposable
    {
        public static NoopScope Instance { get; } = new();

        public void Dispose()
        {
        }
    }
}

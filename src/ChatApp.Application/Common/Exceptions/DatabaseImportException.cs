namespace ChatApp.Application.Common.Exceptions;

public sealed class DatabaseImportException(
    string message,
    Exception? innerException = null,
    string? diagnosticDetails = null)
    : Exception(message, innerException)
{
    public string? DiagnosticDetails { get; } = diagnosticDetails;
}

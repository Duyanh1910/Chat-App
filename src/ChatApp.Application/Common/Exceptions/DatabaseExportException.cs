namespace ChatApp.Application.Common.Exceptions;

public sealed class DatabaseExportException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException);

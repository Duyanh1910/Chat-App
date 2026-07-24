namespace ChatApp.Application.Common.Exceptions;

public sealed class DatabaseImportException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException);

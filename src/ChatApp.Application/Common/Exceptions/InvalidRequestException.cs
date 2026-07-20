namespace ChatApp.Application.Common.Exceptions;

public sealed class InvalidRequestException(string message) : Exception(message);

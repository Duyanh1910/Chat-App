namespace ChatApp.Application.Common.Exceptions;

public sealed class EmailDeliveryException(Exception innerException)
    : Exception("The email provider could not deliver the message.", innerException);

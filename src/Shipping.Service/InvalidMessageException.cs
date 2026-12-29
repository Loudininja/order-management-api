namespace Shipping.Service;

public sealed class InvalidMessageException(string message, Exception? innerException = null)
    : Exception(message, innerException);

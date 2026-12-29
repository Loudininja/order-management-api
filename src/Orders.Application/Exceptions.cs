namespace Orders.Application;

public sealed class OrderNotFoundException(Guid id) : Exception($"Order {id} was not found.");

public sealed class ConcurrentUpdateException(Exception innerException)
    : Exception("The order was changed by another request. Load it again and retry.", innerException);

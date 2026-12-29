namespace Orders.Domain;

public class DomainException(string message) : Exception(message);

public sealed class InvalidOrderStateException(string message) : DomainException(message);

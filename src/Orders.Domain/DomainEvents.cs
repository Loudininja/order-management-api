namespace Orders.Domain;

public interface IDomainEvent;

public sealed record OrderPaidDomainEvent(Order Order, DateTimeOffset PaidAt) : IDomainEvent;

public sealed record OrderCancelledDomainEvent(Order Order, DateTimeOffset CancelledAt) : IDomainEvent;

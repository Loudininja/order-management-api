namespace Orders.Contracts;

public static class OrderEvents
{
    public const string Exchange = "orders";
    public const string Paid = "order.paid";
    public const string Cancelled = "order.cancelled";
}

public sealed record OrderPaid(
    Guid OrderId,
    Guid CustomerId,
    DateTimeOffset PaidAt,
    IReadOnlyList<OrderPaidItem> Items);

public sealed record OrderPaidItem(Guid ProductId, string ProductName, int Quantity);

public sealed record OrderCancelled(Guid OrderId, DateTimeOffset CancelledAt);

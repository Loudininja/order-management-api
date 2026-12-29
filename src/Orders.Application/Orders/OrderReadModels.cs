using Orders.Domain;

namespace Orders.Application.Orders;

public sealed record OrderDetails(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal Total,
    DateTimeOffset PlacedAt,
    DateTimeOffset? PaidAt,
    DateTimeOffset? CancelledAt,
    IReadOnlyList<OrderItemDetails> Items);

public sealed record OrderItemDetails(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity)
{
    public decimal Total => UnitPrice * Quantity;
}

public sealed record OrderSummary(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal Total,
    DateTimeOffset PlacedAt);

public sealed record OrderFilter(Guid? CustomerId, OrderStatus? Status, int Page, int PageSize);

public sealed record Page<T>(IReadOnlyList<T> Items, int Number, int Size, int TotalItems);

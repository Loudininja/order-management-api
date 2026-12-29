namespace Orders.Domain;

public sealed class Order
{
    public const int MaxItems = 50;

    private readonly List<OrderItem> _items = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    private Order()
    {
    }

    public Guid Id { get; private init; }

    public Guid CustomerId { get; private init; }

    public OrderStatus Status { get; private set; }

    public decimal Total { get; private init; }

    public DateTimeOffset PlacedAt { get; private init; }

    public DateTimeOffset? PaidAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items;

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public static Order Place(
        Guid customerId,
        IReadOnlyCollection<(Product Product, int Quantity)> lines,
        DateTimeOffset now)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("An order needs a customer.");
        }

        if (lines.Count is 0 or > MaxItems)
        {
            throw new DomainException($"An order must have between 1 and {MaxItems} items.");
        }

        if (lines.DistinctBy(line => line.Product.Id).Count() != lines.Count)
        {
            throw new DomainException("Each product can appear only once in an order.");
        }

        var items = lines.Select(line => OrderItem.Create(line.Product, line.Quantity)).ToList();
        var order = new Order
        {
            Id = Guid.CreateVersion7(now),
            CustomerId = customerId,
            Status = OrderStatus.Placed,
            Total = items.Sum(item => item.Total),
            PlacedAt = now,
        };
        order._items.AddRange(items);
        return order;
    }

    public void Pay(DateTimeOffset now)
    {
        if (Status != OrderStatus.Placed)
        {
            throw new InvalidOrderStateException($"An order that is {Status} cannot be paid.");
        }

        Status = OrderStatus.Paid;
        PaidAt = now;
        _domainEvents.Add(new OrderPaidDomainEvent(this, now));
    }

    public void Cancel(DateTimeOffset now)
    {
        if (Status == OrderStatus.Cancelled)
        {
            throw new InvalidOrderStateException("The order is already cancelled.");
        }

        Status = OrderStatus.Cancelled;
        CancelledAt = now;
        _domainEvents.Add(new OrderCancelledDomainEvent(this, now));
    }

    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        IDomainEvent[] events = [.. _domainEvents];
        _domainEvents.Clear();
        return events;
    }
}

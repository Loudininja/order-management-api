using Orders.Domain;

namespace Orders.UnitTests;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly Product Keyboard = new(Guid.NewGuid(), "Keyboard", 89.90m);
    private static readonly Product Mouse = new(Guid.NewGuid(), "Mouse", 34.50m);

    [Fact]
    public void Placing_an_order_copies_the_product_and_calculates_the_total()
    {
        var order = Order.Place(Guid.NewGuid(), [(Keyboard, 2), (Mouse, 1)], Now);

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(214.30m, order.Total);
        Assert.Equal(Now, order.PlacedAt);
        Assert.Equal(["Keyboard", "Mouse"], order.Items.Select(item => item.ProductName));
        Assert.Empty(order.DomainEvents);
    }

    [Fact]
    public void An_order_needs_a_customer() =>
        Assert.Throws<DomainException>(() => Order.Place(Guid.Empty, [(Keyboard, 1)], Now));

    [Fact]
    public void An_order_needs_items() =>
        Assert.Throws<DomainException>(() => Order.Place(Guid.NewGuid(), [], Now));

    [Fact]
    public void An_order_has_a_maximum_number_of_items()
    {
        var lines = Enumerable.Range(0, Order.MaxItems + 1)
            .Select(index => (new Product(Guid.NewGuid(), $"Product {index}", 1m), 1))
            .ToList();

        Assert.Throws<DomainException>(() => Order.Place(Guid.NewGuid(), lines, Now));
    }

    [Fact]
    public void A_product_cannot_be_repeated() =>
        Assert.Throws<DomainException>(() => Order.Place(Guid.NewGuid(), [(Mouse, 1), (Mouse, 2)], Now));

    [Theory]
    [InlineData(1, true)]
    [InlineData(OrderItem.MaxQuantity, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(OrderItem.MaxQuantity + 1, false)]
    public void Quantity_has_limits(int quantity, bool accepted)
    {
        var exception = Record.Exception(() => Order.Place(Guid.NewGuid(), [(Mouse, quantity)], Now));

        Assert.Equal(accepted, exception is null);
    }

    [Fact]
    public void Paying_an_order_raises_an_event()
    {
        var order = PlacedOrder();

        order.Pay(Now.AddHours(1));

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(Now.AddHours(1), order.PaidAt);
        Assert.IsType<OrderPaidDomainEvent>(Assert.Single(order.DomainEvents));
    }

    [Fact]
    public void An_order_cannot_be_paid_twice()
    {
        var order = PlacedOrder();
        order.Pay(Now);

        Assert.Throws<InvalidOrderStateException>(() => order.Pay(Now));
        Assert.Single(order.DomainEvents);
    }

    [Fact]
    public void A_cancelled_order_cannot_be_paid_or_cancelled_again()
    {
        var order = PlacedOrder();
        order.Cancel(Now);

        Assert.Throws<InvalidOrderStateException>(() => order.Pay(Now));
        Assert.Throws<InvalidOrderStateException>(() => order.Cancel(Now));
    }

    [Fact]
    public void A_paid_order_can_be_cancelled()
    {
        var order = PlacedOrder();
        order.Pay(Now);

        order.Cancel(Now.AddHours(2));

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(Now.AddHours(2), order.CancelledAt);
        Assert.IsType<OrderCancelledDomainEvent>(order.DomainEvents[^1]);
    }

    [Fact]
    public void Events_are_handed_over_only_once()
    {
        var order = PlacedOrder();
        order.Pay(Now);

        Assert.Single(order.PullDomainEvents());
        Assert.Empty(order.PullDomainEvents());
    }

    private static Order PlacedOrder() => Order.Place(Guid.NewGuid(), [(Keyboard, 1)], Now);
}

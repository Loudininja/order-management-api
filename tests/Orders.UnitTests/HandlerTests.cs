using Orders.Application;
using Orders.Application.Orders;
using Orders.Domain;

namespace Orders.UnitTests;

public sealed class HandlerTests
{
    private static readonly Product Mouse = new(Guid.NewGuid(), "Mouse", 34.50m);
    private readonly InMemoryOrders _orders = new();

    [Fact]
    public async Task Placing_an_order_uses_the_catalog_price()
    {
        var handler = new PlaceOrderHandler(_orders, new InMemoryProducts(Mouse), TimeProvider.System);

        var id = await handler.HandleAsync(
            new PlaceOrder(Guid.NewGuid(), [new PlaceOrderLine(Mouse.Id, 2)]),
            TestContext.Current.CancellationToken);

        Assert.Equal(69.00m, _orders.Saved[id].Total);
    }

    [Fact]
    public async Task An_unknown_product_is_rejected_and_nothing_is_saved()
    {
        var handler = new PlaceOrderHandler(_orders, new InMemoryProducts(Mouse), TimeProvider.System);

        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(
            new PlaceOrder(Guid.NewGuid(), [new PlaceOrderLine(Guid.NewGuid(), 1)]),
            TestContext.Current.CancellationToken));

        Assert.Empty(_orders.Saved);
    }

    [Fact]
    public async Task Changing_an_unknown_order_is_reported()
    {
        var token = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<OrderNotFoundException>(() =>
            new PayOrderHandler(_orders, TimeProvider.System).HandleAsync(new PayOrder(Guid.NewGuid()), token));
        await Assert.ThrowsAsync<OrderNotFoundException>(() =>
            new CancelOrderHandler(_orders, TimeProvider.System).HandleAsync(new CancelOrder(Guid.NewGuid()), token));
    }

    private sealed class InMemoryOrders : IOrderRepository
    {
        private readonly List<Order> _added = [];

        public Dictionary<Guid, Order> Saved { get; } = [];

        public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Saved.GetValueOrDefault(id));

        public void Add(Order order) => _added.Add(order);

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            _added.ForEach(order => Saved[order.Id] = order);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryProducts(params Product[] products) : IProductRepository
    {
        public Task<IReadOnlyList<Product>> FindAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Product>>([.. products.Where(product => ids.Contains(product.Id))]);
    }
}

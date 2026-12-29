using Orders.Domain;

namespace Orders.Application.Orders;

public sealed record PlaceOrder(Guid CustomerId, IReadOnlyList<PlaceOrderLine> Items);

public sealed record PlaceOrderLine(Guid ProductId, int Quantity);

public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    IProductRepository products,
    TimeProvider clock)
{
    public async Task<Guid> HandleAsync(PlaceOrder command, CancellationToken cancellationToken)
    {
        var ids = command.Items.Select(item => item.ProductId).Distinct().ToList();
        var found = (await products.FindAsync(ids, cancellationToken)).ToDictionary(product => product.Id);
        var lines = command.Items
            .Select(item => found.TryGetValue(item.ProductId, out var product)
                ? (product, item.Quantity)
                : throw new DomainException($"Product {item.ProductId} does not exist."))
            .ToList();

        var order = Order.Place(command.CustomerId, lines, clock.GetUtcNow());
        orders.Add(order);
        await orders.SaveChangesAsync(cancellationToken);
        return order.Id;
    }
}

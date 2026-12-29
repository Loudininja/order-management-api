namespace Orders.Application.Orders;

public sealed record CancelOrder(Guid OrderId);

public sealed class CancelOrderHandler(IOrderRepository orders, TimeProvider clock)
{
    public async Task HandleAsync(CancelOrder command, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(command.OrderId, cancellationToken)
            ?? throw new OrderNotFoundException(command.OrderId);
        order.Cancel(clock.GetUtcNow());
        await orders.SaveChangesAsync(cancellationToken);
    }
}

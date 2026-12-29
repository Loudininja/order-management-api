namespace Orders.Application.Orders;

public sealed record PayOrder(Guid OrderId);

public sealed class PayOrderHandler(IOrderRepository orders, TimeProvider clock)
{
    public async Task HandleAsync(PayOrder command, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(command.OrderId, cancellationToken)
            ?? throw new OrderNotFoundException(command.OrderId);
        order.Pay(clock.GetUtcNow());
        await orders.SaveChangesAsync(cancellationToken);
    }
}

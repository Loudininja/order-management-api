using Microsoft.EntityFrameworkCore;
using Orders.Application;
using Orders.Application.Orders;

namespace Orders.Infrastructure.Persistence;

internal sealed class OrderQueries(OrdersDbContext context) : IOrderQueries
{
    public Task<OrderDetails?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        context.Orders
            .AsNoTracking()
            .Where(order => order.Id == id)
            .Select(order => new OrderDetails(
                order.Id,
                order.CustomerId,
                order.Status,
                order.Total,
                order.PlacedAt,
                order.PaidAt,
                order.CancelledAt,
                order.Items
                    .OrderBy(item => item.ProductName)
                    .Select(item => new OrderItemDetails(
                        item.ProductId,
                        item.ProductName,
                        item.UnitPrice,
                        item.Quantity))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<Page<OrderSummary>> ListAsync(OrderFilter filter, CancellationToken cancellationToken)
    {
        var orders = context.Orders.AsNoTracking();
        if (filter.CustomerId is { } customerId)
        {
            orders = orders.Where(order => order.CustomerId == customerId);
        }

        if (filter.Status is { } status)
        {
            orders = orders.Where(order => order.Status == status);
        }

        var total = await orders.CountAsync(cancellationToken);
        var items = await orders
            .OrderByDescending(order => order.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(order => new OrderSummary(
                order.Id,
                order.CustomerId,
                order.Status,
                order.Total,
                order.PlacedAt))
            .ToListAsync(cancellationToken);
        return new Page<OrderSummary>(items, filter.Page, filter.PageSize, total);
    }
}

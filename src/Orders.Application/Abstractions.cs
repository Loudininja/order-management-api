using Orders.Application.Orders;
using Orders.Application.Products;
using Orders.Domain;

namespace Orders.Application;

public interface IOrderRepository
{
    Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(Order order);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}

public interface IOrderQueries
{
    Task<OrderDetails?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Page<OrderSummary>> ListAsync(OrderFilter filter, CancellationToken cancellationToken);
}

public interface IProductQueries
{
    Task<IReadOnlyList<ProductDetails>> ListAsync(CancellationToken cancellationToken);
}

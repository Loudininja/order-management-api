using Microsoft.EntityFrameworkCore;
using Orders.Application;
using Orders.Application.Products;

namespace Orders.Infrastructure.Persistence;

internal sealed class ProductQueries(OrdersDbContext context) : IProductQueries
{
    public async Task<IReadOnlyList<ProductDetails>> ListAsync(CancellationToken cancellationToken) =>
        await context.Products
            .AsNoTracking()
            .OrderBy(product => product.Name)
            .Select(product => new ProductDetails(product.Id, product.Name, product.Price))
            .ToListAsync(cancellationToken);
}

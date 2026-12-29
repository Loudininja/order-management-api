using Orders.Application;

namespace Orders.Api;

internal static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/products", (IProductQueries queries, CancellationToken cancellationToken) =>
                queries.ListAsync(cancellationToken))
            .WithTags("Products")
            .WithSummary("List the products that can be ordered");
}

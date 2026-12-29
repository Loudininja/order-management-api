using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Orders.Application;
using Orders.Application.Orders;
using Orders.Domain;

namespace Orders.Api;

internal static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("/", PlaceAsync)
            .WithSummary("Place an order")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        orders.MapGet("/{id:guid}", GetAsync)
            .WithName("GetOrder")
            .WithSummary("Get an order with its items");
        orders.MapGet("/", ListAsync)
            .WithSummary("List orders, newest first");
        orders.MapPost("/{id:guid}/payment", PayAsync)
            .WithSummary("Confirm the payment of an order")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        orders.MapPost("/{id:guid}/cancellation", CancelAsync)
            .WithSummary("Cancel an order")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<CreatedAtRoute<PlaceOrderResponse>> PlaceAsync(
        PlaceOrderRequest request,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new PlaceOrder(
            request.CustomerId,
            [.. request.Items.Select(item => new PlaceOrderLine(item.ProductId, item.Quantity))]);
        var id = await handler.HandleAsync(command, cancellationToken);
        return TypedResults.CreatedAtRoute(new PlaceOrderResponse(id), "GetOrder", new { id });
    }

    private static async Task<Results<Ok<OrderDetails>, NotFound>> GetAsync(
        Guid id,
        IOrderQueries queries,
        CancellationToken cancellationToken) =>
        await queries.GetAsync(id, cancellationToken) is { } order
            ? TypedResults.Ok(order)
            : TypedResults.NotFound();

    private static Task<Page<OrderSummary>> ListAsync(
        IOrderQueries queries,
        CancellationToken cancellationToken,
        Guid? customerId = null,
        OrderStatus? status = null,
        [Range(1, 10_000)] int page = 1,
        [Range(1, 100)] int pageSize = 20) =>
        queries.ListAsync(new OrderFilter(customerId, status, page, pageSize), cancellationToken);

    private static async Task<NoContent> PayAsync(
        Guid id,
        PayOrderHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new PayOrder(id), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> CancelAsync(
        Guid id,
        CancelOrderHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new CancelOrder(id), cancellationToken);
        return TypedResults.NoContent();
    }
}

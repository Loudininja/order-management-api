using System.ComponentModel.DataAnnotations;

namespace Orders.Api;

public sealed record PlaceOrderRequest(
    Guid CustomerId,
    [Required] IReadOnlyList<PlaceOrderRequestItem> Items);

public sealed record PlaceOrderRequestItem(Guid ProductId, int Quantity);

public sealed record PlaceOrderResponse(Guid Id);

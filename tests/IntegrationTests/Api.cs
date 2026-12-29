using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Orders.Api;
using Orders.Application.Orders;
using Shipping.Service;

namespace IntegrationTests;

internal static class Api
{
    public static readonly Guid Keyboard = new("0197a000-0000-7000-8000-000000000001");
    public static readonly Guid Mouse = new("0197a000-0000-7000-8000-000000000002");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static async Task<Guid> PlaceOrderAsync(this HttpClient orders, Guid? customerId = null)
    {
        var response = await orders.PostAsJsonAsync(
            "/orders",
            new PlaceOrderRequest(customerId ?? Guid.NewGuid(), [new(Keyboard, 2), new(Mouse, 1)]),
            Token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>(Token))!.Id;
    }

    public static async Task<HttpStatusCode> PayAsync(this HttpClient orders, Guid id) =>
        (await orders.PostAsync($"/orders/{id}/payment", null, Token)).StatusCode;

    public static async Task<HttpStatusCode> CancelAsync(this HttpClient orders, Guid id) =>
        (await orders.PostAsync($"/orders/{id}/cancellation", null, Token)).StatusCode;

    public static Task<OrderDetails?> GetOrderAsync(this HttpClient orders, Guid id) =>
        orders.GetFromJsonAsync<OrderDetails>($"/orders/{id}", Json, Token);

    public static Task<Page<OrderSummary>?> ListOrdersAsync(this HttpClient orders, string query) =>
        orders.GetFromJsonAsync<Page<OrderSummary>>($"/orders?{query}", Json, Token);

    public static async Task<ShipmentView> WaitForShipmentAsync(
        this HttpClient shipping,
        Guid orderId,
        ShipmentStatus status)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        while (true)
        {
            var response = await shipping.GetAsync($"/shipments/{orderId}", timeout.Token);
            if (response.IsSuccessStatusCode
                && await response.Content.ReadFromJsonAsync<ShipmentView>(Json, timeout.Token) is { } shipment
                && shipment.Status == status)
            {
                return shipment;
            }

            await Task.Delay(100, timeout.Token);
        }
    }
}

internal sealed record ShipmentView(Guid OrderId, Guid CustomerId, int Units, ShipmentStatus Status);

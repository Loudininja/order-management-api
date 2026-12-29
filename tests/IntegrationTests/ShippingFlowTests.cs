using System.Net;
using System.Text;
using System.Text.Json;
using Npgsql;
using Orders.Contracts;
using RabbitMQ.Client;
using Shipping.Service;

namespace IntegrationTests;

public sealed class ShippingFlowTests(SystemFixture system)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Paying_an_order_creates_a_shipment()
    {
        var customerId = Guid.NewGuid();
        var id = await system.Orders.PlaceOrderAsync(customerId);

        Assert.Equal(HttpStatusCode.NoContent, await system.Orders.PayAsync(id));

        var shipment = await system.Shipping.WaitForShipmentAsync(id, ShipmentStatus.Preparing);
        Assert.Equal(customerId, shipment.CustomerId);
        Assert.Equal(3, shipment.Units);
    }

    [Fact]
    public async Task Cancelling_a_paid_order_cancels_the_shipment()
    {
        var id = await system.Orders.PlaceOrderAsync();
        await system.Orders.PayAsync(id);
        await system.Orders.CancelAsync(id);

        await system.Shipping.WaitForShipmentAsync(id, ShipmentStatus.Cancelled);
    }

    [Fact]
    public async Task An_order_that_was_not_paid_has_no_event_and_no_shipment()
    {
        var id = await system.Orders.PlaceOrderAsync();

        Assert.Equal(0L, await CountAsync(
            system.OrdersDatabase,
            "SELECT count(*) FROM outbox_messages WHERE content->>'orderId' = $1",
            id.ToString()));
        var response = await system.Shipping.GetAsync($"/shipments/{id}", Token);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_repeated_message_is_processed_only_once()
    {
        var orderId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var paid = JsonSerializer.Serialize(
            new OrderPaid(orderId, Guid.NewGuid(), DateTimeOffset.UtcNow, [new(Api.Mouse, "Mouse", 4)]),
            JsonSerializerOptions.Web);
        var next = Guid.NewGuid();

        await PublishAsync(OrderEvents.Paid, messageId, paid);
        await PublishAsync(OrderEvents.Paid, messageId, paid);
        await PublishAsync(OrderEvents.Paid, Guid.NewGuid(), paid.Replace(orderId.ToString(), next.ToString()));

        Assert.Equal(4, (await system.Shipping.WaitForShipmentAsync(orderId, ShipmentStatus.Preparing)).Units);
        await system.Shipping.WaitForShipmentAsync(next, ShipmentStatus.Preparing);
        Assert.Equal(1L, await CountAsync(
            system.ShippingDatabase,
            "SELECT count(*) FROM processed_messages WHERE id = $1",
            messageId));
    }

    [Fact]
    public async Task An_invalid_message_goes_to_the_dead_letter_queue()
    {
        var messageId = Guid.NewGuid();

        await PublishAsync(OrderEvents.Paid, messageId, "not json");

        await using var connection = await system.ConnectToRabbitMqAsync(Token);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: Token);
        BasicGetResult? dead = null;
        for (var attempt = 0; dead is null && attempt < 100; attempt++)
        {
            await Task.Delay(100, Token);
            dead = await channel.BasicGetAsync(OrderEventsConsumer.DeadLetterQueue, autoAck: true, Token);
        }

        Assert.Equal(messageId.ToString(), dead?.BasicProperties.MessageId);
    }

    private async Task PublishAsync(string type, Guid messageId, string content)
    {
        await system.Shipping.GetAsync("/health", Token);
        await using var connection = await system.ConnectToRabbitMqAsync(Token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            Token);
        await channel.BasicPublishAsync(
            OrderEvents.Exchange,
            type,
            mandatory: true,
            new BasicProperties { MessageId = messageId.ToString(), Persistent = true },
            Encoding.UTF8.GetBytes(content),
            Token);
    }

    private static async Task<long> CountAsync(string database, string sql, object parameter)
    {
        await using var connection = new NpgsqlConnection(database);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(sql, connection) { Parameters = { new() { Value = parameter } } };
        return (long)(await command.ExecuteScalarAsync(Token))!;
    }
}

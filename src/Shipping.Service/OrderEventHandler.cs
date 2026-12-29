using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orders.Contracts;

namespace Shipping.Service;

public sealed class OrderEventHandler(
    ShippingDbContext context,
    TimeProvider clock,
    ILogger<OrderEventHandler> logger)
{
    public async Task HandleAsync(
        Guid messageId,
        string type,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken)
    {
        if (await context.ProcessedMessages.AnyAsync(message => message.Id == messageId, cancellationToken))
        {
            logger.LogInformation("Message {MessageId} was already processed", messageId);
            return;
        }

        switch (type)
        {
            case OrderEvents.Paid:
                Prepare(Deserialize<OrderPaid>(body));
                break;
            case OrderEvents.Cancelled:
                await CancelAsync(Deserialize<OrderCancelled>(body), cancellationToken);
                break;
            default:
                throw new InvalidMessageException($"Unknown message type '{type}'.");
        }

        context.ProcessedMessages.Add(new ProcessedMessage(messageId, clock.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
    }

    private static T Deserialize<T>(ReadOnlyMemory<byte> body)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body.Span, JsonSerializerOptions.Web)
                ?? throw new InvalidMessageException("The message is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidMessageException("The message is not valid JSON.", exception);
        }
    }

    private void Prepare(OrderPaid paid) => context.Shipments.Add(
        Shipment.Prepare(paid.OrderId, paid.CustomerId, paid.Items.Sum(item => item.Quantity), clock.GetUtcNow()));

    private async Task CancelAsync(OrderCancelled cancelled, CancellationToken cancellationToken)
    {
        var shipment = await context.Shipments.FindAsync([cancelled.OrderId], cancellationToken);
        shipment?.Cancel();
    }
}

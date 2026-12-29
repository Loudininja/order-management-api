using System.Text.Json;
using Orders.Contracts;
using Orders.Domain;

namespace Orders.Infrastructure.Messaging;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public long Sequence { get; private init; }

    public Guid MessageId { get; private init; }

    public string Type { get; private init; } = string.Empty;

    public string Content { get; private init; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private init; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public static OutboxMessage From(IDomainEvent domainEvent) => domainEvent switch
    {
        OrderPaidDomainEvent paid => Create(OrderEvents.Paid, ToContract(paid), paid.PaidAt),
        OrderCancelledDomainEvent cancelled => Create(
            OrderEvents.Cancelled,
            new OrderCancelled(cancelled.Order.Id, cancelled.CancelledAt),
            cancelled.CancelledAt),
        _ => throw new NotSupportedException($"{domainEvent.GetType().Name} has no integration event."),
    };

    public void MarkAsPublished(DateTimeOffset now) => PublishedAt = now;

    private static OrderPaid ToContract(OrderPaidDomainEvent paid) => new(
        paid.Order.Id,
        paid.Order.CustomerId,
        paid.PaidAt,
        [.. paid.Order.Items.Select(item => new OrderPaidItem(item.ProductId, item.ProductName, item.Quantity))]);

    private static OutboxMessage Create<T>(string type, T content, DateTimeOffset occurredAt) => new()
    {
        MessageId = Guid.CreateVersion7(occurredAt),
        Type = type,
        Content = JsonSerializer.Serialize(content, JsonSerializerOptions.Web),
        OccurredAt = occurredAt,
    };
}

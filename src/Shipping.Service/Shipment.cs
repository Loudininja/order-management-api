namespace Shipping.Service;

public enum ShipmentStatus
{
    Preparing,
    Cancelled,
}

public sealed class Shipment
{
    private Shipment()
    {
    }

    public Guid OrderId { get; private init; }

    public Guid CustomerId { get; private init; }

    public int Units { get; private init; }

    public ShipmentStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }

    public static Shipment Prepare(Guid orderId, Guid customerId, int units, DateTimeOffset now) => new()
    {
        OrderId = orderId,
        CustomerId = customerId,
        Units = units,
        Status = ShipmentStatus.Preparing,
        CreatedAt = now,
    };

    public void Cancel() => Status = ShipmentStatus.Cancelled;
}

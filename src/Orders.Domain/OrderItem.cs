namespace Orders.Domain;

public sealed class OrderItem
{
    public const int MaxQuantity = 100;

    private OrderItem()
    {
    }

    public Guid ProductId { get; private init; }

    public string ProductName { get; private init; } = string.Empty;

    public decimal UnitPrice { get; private init; }

    public int Quantity { get; private init; }

    public decimal Total => UnitPrice * Quantity;

    internal static OrderItem Create(Product product, int quantity)
    {
        if (quantity is < 1 or > MaxQuantity)
        {
            throw new DomainException($"Quantity of {product.Name} must be between 1 and {MaxQuantity}.");
        }

        return new OrderItem
        {
            ProductId = product.Id,
            ProductName = product.Name,
            UnitPrice = product.Price,
            Quantity = quantity,
        };
    }
}

namespace Orders.Domain;

public sealed class Product(Guid id, string name, decimal price)
{
    public Guid Id { get; } = id;

    public string Name { get; } = name;

    public decimal Price { get; } = price;
}

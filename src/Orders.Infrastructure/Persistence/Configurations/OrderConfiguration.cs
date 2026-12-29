using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orders.Domain;

namespace Orders.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(order => order.Total).HasPrecision(18, 2);
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
        builder.Ignore(order => order.DomainEvents);
        builder.HasIndex(order => order.CustomerId);
        builder.OwnsMany(order => order.Items, items =>
        {
            items.ToTable("order_items");
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey("OrderId", nameof(OrderItem.ProductId));
            items.Property(item => item.ProductId).ValueGeneratedNever();
            items.Property(item => item.ProductName).HasMaxLength(120);
            items.Property(item => item.UnitPrice).HasPrecision(18, 2);
            items.Ignore(item => item.Total);
        });
        builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

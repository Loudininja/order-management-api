using Microsoft.EntityFrameworkCore;

namespace Shipping.Service;

public sealed class ShippingDbContext(DbContextOptions<ShippingDbContext> options) : DbContext(options)
{
    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Shipment>(shipment =>
        {
            shipment.HasKey(item => item.OrderId);
            shipment.Property(item => item.OrderId).ValueGeneratedNever();
            shipment.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        });
        modelBuilder.Entity<ProcessedMessage>()
            .Property(message => message.Id)
            .ValueGeneratedNever();
    }
}

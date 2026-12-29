using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orders.Domain;

namespace Orders.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.Property(product => product.Name).HasMaxLength(120);
        builder.Property(product => product.Price).HasPrecision(18, 2);
        builder.HasData(
            new Product(new Guid("0197a000-0000-7000-8000-000000000001"), "Mechanical keyboard", 89.90m),
            new Product(new Guid("0197a000-0000-7000-8000-000000000002"), "Wireless mouse", 34.50m),
            new Product(new Guid("0197a000-0000-7000-8000-000000000003"), "27-inch monitor", 249.00m),
            new Product(new Guid("0197a000-0000-7000-8000-000000000004"), "USB-C dock", 119.00m));
    }
}

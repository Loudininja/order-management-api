using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orders.Infrastructure.Messaging;

namespace Orders.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(message => message.Sequence);
        builder.Property(message => message.Sequence).UseIdentityAlwaysColumn();
        builder.Property(message => message.Type).HasMaxLength(100);
        builder.Property(message => message.Content).HasColumnType("jsonb");
        builder.HasIndex(message => message.Sequence)
            .HasFilter("published_at IS NULL")
            .HasDatabaseName("ix_outbox_messages_pending");
    }
}

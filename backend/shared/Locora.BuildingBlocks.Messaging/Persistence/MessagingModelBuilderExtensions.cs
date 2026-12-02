using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Locora.BuildingBlocks.Messaging.Persistence;

public static class MessagingModelBuilderExtensions
{
    /// <summary>
    /// Maps the outbox table. Called from each service's <c>OnModelCreating</c> so the
    /// table lives in that service's own database.
    /// </summary>
    public static ModelBuilder ApplyOutbox(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(message => message.Id);

            builder.Property(message => message.EventType).IsRequired().HasMaxLength(200);
            builder.Property(message => message.Payload).IsRequired();
            builder.Property(message => message.CorrelationId).IsRequired().HasMaxLength(128);
            builder.Property(message => message.OccurredAt).IsRequired();
            builder.Property(message => message.Status).HasConversion<int>().IsRequired();
            builder.Property(message => message.Error).HasMaxLength(2000);

            builder.HasIndex(message => message.EventId).IsUnique();
            builder.HasIndex(message => new { message.Status, message.OccurredAt });
        });

        return modelBuilder;
    }

    public static ModelBuilder ApplyInbox(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<InboxMessage>(builder =>
        {
            builder.ToTable("inbox_messages");
            builder.HasKey(message => message.Id);

            builder.Property(message => message.EventType).IsRequired().HasMaxLength(200);
            builder.Property(message => message.ReceivedAt).IsRequired();
            builder.Property(message => message.Status).HasConversion<int>().IsRequired();
            builder.Property(message => message.Error).HasMaxLength(2000);

            builder.HasIndex(message => message.EventId).IsUnique();
            builder.HasIndex(message => message.Status);
        });

        return modelBuilder;
    }
}

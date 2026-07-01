using Microsoft.EntityFrameworkCore;
using WarehouseExecution.Api.Domain;

namespace WarehouseExecution.Api.Data;

public sealed class WarehouseDbContext : DbContext
{
    public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : base(options)
    {
    }

    public DbSet<FulfillmentOrder> FulfillmentOrders => Set<FulfillmentOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FulfillmentOrder>(order =>
        {
            order.HasKey(o => o.Id);
            // Client-assigned Guid keys: tell EF never to treat a non-default key as an
            // existing row, so entities added to a loaded aggregate are inserted, not updated.
            order.Property(o => o.Id).ValueGeneratedNever();
            order.Property(o => o.OrderNumber).IsRequired().HasMaxLength(64);
            order.HasIndex(o => o.OrderNumber).IsUnique();
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(16);

            // Monotonic revision counter, bumped on every state change. On SQL Server this
            // would be a [Timestamp]/rowversion to get provider-enforced optimistic concurrency;
            // SQLite has no rowversion type, so the counter is tracked but not used as a token.
            order.Property(o => o.Version);

            order.OwnsMany(o => o.Lines, line =>
            {
                line.WithOwner().HasForeignKey("FulfillmentOrderId");
                line.Property<int>("Id");
                line.HasKey("Id");
                line.Property(l => l.Sku).IsRequired().HasMaxLength(64);
            });

            order.OwnsMany(o => o.PickTasks, task =>
            {
                task.WithOwner().HasForeignKey("FulfillmentOrderId");
                task.HasKey(t => t.Id);
                task.Property(t => t.Id).ValueGeneratedNever();
                task.Property(t => t.Sku).IsRequired().HasMaxLength(64);
                task.Property(t => t.Location).IsRequired().HasMaxLength(32);
                task.Property(t => t.Status).HasConversion<string>().HasMaxLength(16);
            });

            order.Navigation(o => o.Lines).AutoInclude();
            order.Navigation(o => o.PickTasks).AutoInclude();
        });
    }
}

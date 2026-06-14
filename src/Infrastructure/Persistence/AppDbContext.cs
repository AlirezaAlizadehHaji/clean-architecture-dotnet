using System.Text.Json;
using CleanArchitecture.Application.Common;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Events;
using CleanArchitecture.Domain.ValueObjects;
using CleanArchitecture.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CleanArchitecture.Infrastructure.Persistence;

public class AppDbContext : DbContext, IUnitOfWork
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Order>(b =>
        {
            b.HasKey(o => o.Id);
            b.Property(o => o.Id).HasConversion(id => id.Value, v => OrderId.From(v));
            b.Property(o => o.Status).HasConversion<string>();
            b.OwnsOne(o => o.TotalAmount);  // ignored — computed from items
            b.HasMany<OrderItem>("_items").WithOne().HasForeignKey("OrderId");
            b.Ignore(o => o.DomainEvents);
            b.Ignore(o => o.TotalAmount);
        });

        mb.Entity<OrderItem>(b =>
        {
            b.HasKey(i => i.Id);
            b.OwnsOne(i => i.UnitPrice, m =>
            {
                m.Property(p => p.Amount).HasColumnName("UnitPrice");
                m.Property(p => p.Currency).HasColumnName("Currency");
            });
        });

        mb.Entity<OutboxMessage>(b => b.HasKey(m => m.Id));
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        InterceptDomainEvents();
        return await base.SaveChangesAsync(ct);
    }

    private void InterceptDomainEvents()
    {
        var aggregates = ChangeTracker.Entries<Order>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                OutboxMessages.Add(new OutboxMessage
                {
                    EventType = domainEvent.GetType().AssemblyQualifiedName!,
                    Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType())
                });
            }
            aggregate.ClearDomainEvents();
        }
    }
}

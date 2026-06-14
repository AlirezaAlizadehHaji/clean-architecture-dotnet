using CleanArchitecture.Domain.ValueObjects;

namespace CleanArchitecture.Domain.Events;

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}

public record OrderCreatedEvent(OrderId OrderId, string CustomerId) : DomainEvent;

public record OrderSubmittedEvent(OrderId OrderId, string CustomerId, Money Total) : DomainEvent;

public record OrderPaidEvent(OrderId OrderId, Money Amount) : DomainEvent;

public record OrderCancelledEvent(OrderId OrderId) : DomainEvent;

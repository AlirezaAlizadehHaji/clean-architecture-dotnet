using CleanArchitecture.Domain.Events;
using CleanArchitecture.Domain.ValueObjects;

namespace CleanArchitecture.Domain.Entities;

public class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    private Order() { }

    public OrderId Id { get; private set; } = null!;
    public string CustomerId { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public Money TotalAmount => _items.Aggregate(Money.Zero, (sum, item) => sum + item.LineTotal);
    public DateTime CreatedAt { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static Order Create(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        var order = new Order
        {
            Id = OrderId.New(),
            CustomerId = customerId,
            Status = OrderStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        order._domainEvents.Add(new OrderCreatedEvent(order.Id, customerId));
        return order;
    }

    public void AddItem(string productId, string productName, Money unitPrice, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Cannot modify a submitted order.");

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is not null)
            existing.IncreaseQuantity(quantity);
        else
            _items.Add(OrderItem.Create(productId, productName, unitPrice, quantity));
    }

    public void Submit()
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Only draft orders can be submitted.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot submit an empty order.");

        Status = OrderStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        _domainEvents.Add(new OrderSubmittedEvent(Id, CustomerId, TotalAmount));
    }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Submitted)
            throw new InvalidOperationException("Only submitted orders can be marked as paid.");

        Status = OrderStatus.Paid;
        _domainEvents.Add(new OrderPaidEvent(Id, TotalAmount));
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Paid)
            throw new InvalidOperationException("Paid orders cannot be cancelled.");

        Status = OrderStatus.Cancelled;
        _domainEvents.Add(new OrderCancelledEvent(Id));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

public enum OrderStatus
{
    Draft,
    Submitted,
    Paid,
    Cancelled
}

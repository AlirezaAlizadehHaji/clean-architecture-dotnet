using CleanArchitecture.Application.Common;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Interfaces;
using CleanArchitecture.Domain.ValueObjects;
using MediatR;

namespace CleanArchitecture.Application.Commands.CreateOrder;

public record CreateOrderCommand(string CustomerId, IReadOnlyList<OrderLineDto> Lines) : IRequest<OrderId>;

public record OrderLineDto(string ProductId, string ProductName, decimal UnitPrice, int Quantity, string Currency = "USD");

internal sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderId>
{
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork _uow;

    public CreateOrderCommandHandler(IOrderRepository orders, IUnitOfWork uow)
    {
        _orders = orders;
        _uow = uow;
    }

    public async Task<OrderId> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var order = Order.Create(request.CustomerId);

        foreach (var line in request.Lines)
            order.AddItem(line.ProductId, line.ProductName, new Money(line.UnitPrice, line.Currency), line.Quantity);

        order.Submit();

        await _orders.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct);

        return order.Id;
    }
}

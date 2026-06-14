# clean-architecture-dotnet

A production-grade reference implementation of **Clean Architecture** in .NET Core, demonstrating the patterns I use daily in distributed backend systems.

## What this covers

| Pattern | Where |
|---------|-------|
| **Domain-Driven Design** | Aggregates, Entities, Value Objects, Domain Events |
| **CQRS** | Commands and Queries via MediatR |
| **Outbox Pattern** | Reliable event publishing with at-least-once delivery |
| **Repository Pattern** | Persistence abstraction behind domain interfaces |
| **Clean Architecture** | Strict dependency inversion: Domain ← Application ← Infrastructure ← API |

## Project Structure

```
src/
├── Domain/              # Zero dependencies — pure business logic
│   ├── Entities/        # Order (aggregate root), OrderItem
│   ├── ValueObjects/    # Money, OrderId
│   ├── Events/          # Domain events (OrderCreated, OrderSubmitted, OrderPaid)
│   └── Interfaces/      # IOrderRepository
├── Application/         # Use cases, orchestration, no framework coupling
│   ├── Commands/        # CreateOrder, ProcessPayment
│   ├── Queries/         # GetOrder
│   └── Common/          # IUnitOfWork
├── Infrastructure/      # EF Core, Kafka, SQL Server
│   ├── Persistence/     # AppDbContext, OrderRepository
│   └── Messaging/       # OutboxMessage, OutboxProcessor, KafkaEventPublisher
└── API/                 # ASP.NET Core controllers, DI wiring, Swagger
```

## Domain Model: Order

The `Order` aggregate enforces its own invariants and emits domain events:

```csharp
var order = Order.Create(customerId);
order.AddItem("SKU-001", "Widget", new Money(29.99m), quantity: 3);
order.Submit();   // → raises OrderSubmittedEvent via Outbox
order.MarkAsPaid(); // → raises OrderPaidEvent
```

`Money` is an immutable value object with currency-safe arithmetic:
```csharp
var total = new Money(100m, "USD") + new Money(50m, "USD"); // Money(150, "USD")
```

## Outbox Pattern

Domain events are not published directly to Kafka. Instead, `AppDbContext.SaveChangesAsync` intercepts events from aggregates and writes them to an `OutboxMessages` table **in the same transaction**. A background `OutboxProcessor` polls and publishes them:

```
[HTTP Request]
     │
     ▼
[Command Handler] ──saves──▶ [Orders table]
                  ──saves──▶ [OutboxMessages table]   (same DB transaction)
                       │
               [OutboxProcessor]  (background service, polls every 5s)
                       │
                       ▼
                  [Kafka topic]
```

This guarantees no event is lost if the process crashes between saving and publishing.

## Running locally

```bash
# Start dependencies
docker compose up -d sqlserver kafka

# Run migrations
dotnet ef database update --project src/Infrastructure

# Start API
dotnet run --project src/API
# Swagger: https://localhost:5001/swagger
```

## Tech Stack

- .NET 8 / ASP.NET Core
- MediatR (CQRS pipeline)
- Entity Framework Core + SQL Server
- Confluent.Kafka
- Swagger / OpenAPI

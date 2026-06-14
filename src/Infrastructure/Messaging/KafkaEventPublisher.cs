using System.Text.Json;
using CleanArchitecture.Domain.Events;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Infrastructure.Messaging;

internal sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(IConfiguration config, ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            Acks = Acks.All,
            EnableIdempotence = true,
        };
        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    public async Task PublishAsync(IDomainEvent domainEvent, CancellationToken ct = default)
    {
        var topic = domainEvent.GetType().Name.ToLowerInvariant().Replace("event", "");
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());

        var message = new Message<string, string>
        {
            Key = domainEvent.EventId.ToString(),
            Value = payload
        };

        var result = await _producer.ProduceAsync(topic, message, ct);
        _logger.LogInformation("Published {Event} to {Topic} [{Offset}]",
            domainEvent.GetType().Name, result.Topic, result.Offset);
    }

    public void Dispose() => _producer.Dispose();
}

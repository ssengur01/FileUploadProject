using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Shared.Messaging.Abstractions;


public interface IEventBus
{
    Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class, IIntegrationEvent;
}

public class EventBus : IEventBus
{
    private readonly IServiceProvider _serviceProvider;

    public EventBus(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class, IIntegrationEvent
    {
        // MassTransit Kafka require using ITopicProducer for publishing
        var producer = _serviceProvider.GetRequiredService<ITopicProducer<string, IIntegrationEvent>>();
        await producer.Produce(Guid.NewGuid().ToString(), @event, cancellationToken);
    }
}

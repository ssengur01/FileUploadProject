using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using HR.Shared.Core.Interfaces;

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
        // Resolve lazily to avoid StackOverflow due to circular constructor DI
        var producerProvider = _serviceProvider.GetRequiredService<ITopicProducerProvider>();
        var topicName = GetTopicNameFor(typeof(T));
        var producer = producerProvider.GetProducer<string, T>(new Uri($"topic:{topicName}"));

        await producer.Produce(Guid.NewGuid().ToString(), @event, cancellationToken);
    }

    private string GetTopicNameFor(Type type)
    {
        if (type == typeof(HR.Shared.Contracts.Events.DocumentProcessedEvent)) return "document-processed";
        if (type == typeof(HR.Shared.Contracts.Events.BlockchainConfirmedEvent)) return "blockchain-confirmed";
        if (type == typeof(HR.Shared.Contracts.Events.FileUploadedEvent)) return "file-uploaded";
        if (type == typeof(HR.Shared.Contracts.Events.FileDeletedEvent)) return "file-deleted";
        if (type == typeof(HR.Shared.Contracts.Events.UserRegisteredEvent)) return "user-registered";
        if (type == typeof(HR.Shared.Contracts.Events.SendNotificationEvent)) return "send-notification";
        
        // Fallback or explicit mapping not defined
        return "hr-system-events";
    }
}

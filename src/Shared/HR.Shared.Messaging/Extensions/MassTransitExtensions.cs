using System.Reflection;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HR.Shared.Messaging.Abstractions;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;

namespace HR.Shared.Messaging.Extensions;

/// <summary>
/// Tüm mikroservislerin Kafka'ya bağlanmasını kolaylaştıran extension method'lar.
/// Program.cs'de tek satırla MassTransit yapılandırması yapılmasını sağlar.
/// </summary>
public static class MassTransitExtensions
{
    // Map of event types to their Kafka topic names
    private static readonly Dictionary<Type, string> TopicMap = new()
    {
        [typeof(DocumentProcessedEvent)] = "document-processed",
        [typeof(BlockchainConfirmedEvent)] = "blockchain-confirmed",
        [typeof(FileUploadedEvent)] = "file-uploaded",
        [typeof(FileDeletedEvent)] = "file-deleted",
        [typeof(UserRegisteredEvent)] = "user-registered",
        [typeof(SendNotificationEvent)] = "send-notification",
    };

    public static IServiceCollection AddSharedMessaging(
        this IServiceCollection services, 
        IConfiguration configuration,
        Assembly? consumersAssembly = null)
    {
        services.AddScoped<IEventBus, EventBus>();

        services.AddMassTransit(config =>
        {
            config.SetKebabCaseEndpointNameFormatter();

            config.UsingInMemory((context, cfg) =>
            {
                cfg.ConfigureEndpoints(context);
            });

            config.AddRider(rider =>
            {
                if (consumersAssembly != null)
                {
                    rider.AddConsumers(consumersAssembly);
                }

                // Producers for all integration events — one topic per event type
                rider.AddProducer<string, DocumentProcessedEvent>("document-processed");
                rider.AddProducer<string, BlockchainConfirmedEvent>("blockchain-confirmed");
                rider.AddProducer<string, FileUploadedEvent>("file-uploaded");
                rider.AddProducer<string, FileDeletedEvent>("file-deleted");
                rider.AddProducer<string, UserRegisteredEvent>("user-registered");
                rider.AddProducer<string, SendNotificationEvent>("send-notification");

                rider.UsingKafka((context, k) =>
                {
                    var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
                    k.Host(bootstrapServers);

                    var consumerGroup = Assembly.GetEntryAssembly()?.GetName().Name ?? "hr-consumer-group";

                    if (consumersAssembly != null)
                    {
                        // Build a map: MessageType -> List<ConsumerType>
                        var consumersByMessage = consumersAssembly.GetTypes()
                            .Where(t => t.IsClass && !t.IsAbstract)
                            .SelectMany(t => t.GetInterfaces()
                                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IConsumer<>))
                                .Select(i => new { ConsumerType = t, MessageType = i.GetGenericArguments()[0] }))
                            .GroupBy(x => x.MessageType)
                            .ToDictionary(g => g.Key, g => g.Select(x => x.ConsumerType).ToList());

                        // Register topic endpoint for each event type that has a consumer in this service
                        void RegisterEndpoint<TMessage>(string topicSuffix)
                            where TMessage : class
                        {
                            if (!consumersByMessage.TryGetValue(typeof(TMessage), out var consumers)) return;

                            k.TopicEndpoint<string, TMessage>(
                                TopicMap[typeof(TMessage)],
                                $"{consumerGroup}-{topicSuffix}",
                                e =>
                                {
                                    e.AutoOffsetReset = Confluent.Kafka.AutoOffsetReset.Earliest;
                                    // Register each consumer that handles TMessage on this endpoint
                                    foreach (var consumerType in consumers)
                                    {
                                        e.ConfigureConsumer(context, consumerType);
                                    }
                                });
                        }

                        RegisterEndpoint<DocumentProcessedEvent>("DocumentProcessed");
                        RegisterEndpoint<BlockchainConfirmedEvent>("BlockchainConfirmed");
                        RegisterEndpoint<FileUploadedEvent>("FileUploaded");
                        RegisterEndpoint<FileDeletedEvent>("FileDeleted");
                        RegisterEndpoint<UserRegisteredEvent>("UserRegistered");
                        RegisterEndpoint<SendNotificationEvent>("SendNotification");
                    }
                });
            });
        });

        return services;
    }
}

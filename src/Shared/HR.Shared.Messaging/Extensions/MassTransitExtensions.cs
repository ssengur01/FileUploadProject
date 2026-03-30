using System.Reflection;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Messaging.Extensions;

/// <summary>
/// Tüm mikroservislerin RabbitMQ'ya bağlanmasını kolaylaştıran extension method'lar.
/// Program.cs'de tek satırla MassTransit yapılandırması yapılmasını sağlar.
/// </summary>
public static class MassTransitExtensions
{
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

                // Register a single producer for the base integration event interface
                rider.AddProducer<string, IIntegrationEvent>("hr-system-events");

                rider.UsingKafka((context, k) =>
                {
                    var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
                    k.Host(bootstrapServers);

                    var consumerGroup = Assembly.GetEntryAssembly()?.GetName().Name ?? "hr-consumer-group";
                    k.TopicEndpoint<string, IIntegrationEvent>("hr-system-events", consumerGroup, e =>
                    {
                        e.CreateIfMissing(t =>
                        {
                            t.NumPartitions = 1;
                            t.ReplicationFactor = 1;
                        });

                        if (consumersAssembly != null)
                        {
                            e.ConfigureConsumers(context);
                        }
                    });
                });
            });
        });

        return services;
    }
}

using HR.Messaging.Application.Consumers;
using HR.Messaging.Application.Factories;
using HR.Shared.Messaging.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Messaging.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingApplication(this IServiceCollection services, IConfiguration configuration)
    {
        // Ana mikroservis (orkestratör) artık consumer barındırmayacak, 
        // sadece event fırlatacak. Alt servisler kendi tiplerini yakalayacak.
        services.AddSharedMessaging(configuration); 

        services.AddTransient<NotificationProviderFactory>();

        return services;
    }
}

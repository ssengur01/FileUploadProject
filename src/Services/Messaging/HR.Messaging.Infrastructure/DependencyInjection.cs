using HR.Messaging.Domain.Interfaces;
using HR.Messaging.Infrastructure.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Messaging.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTransient<INotificationProvider, SmtpNotificationProvider>();
        services.AddTransient<INotificationProvider, MockSmsNotificationProvider>();
        
        return services;
    }
}

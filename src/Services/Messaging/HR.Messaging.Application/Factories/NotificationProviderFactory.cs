using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.Application.Factories;

public class NotificationProviderFactory
{
    private readonly IEnumerable<INotificationProvider> _providers;
    private readonly ILogger<NotificationProviderFactory> _logger;

    public NotificationProviderFactory(IEnumerable<INotificationProvider> providers, ILogger<NotificationProviderFactory> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public INotificationProvider GetProvider(NotificationType notificationType, ProviderType? preferredProvider = null)
    {
        var providers = _providers.ToList();

        if (preferredProvider.HasValue)
        {
            var provider = providers.FirstOrDefault(p => p.ProviderType == preferredProvider.Value && p.NotificationType == notificationType);
            if (provider != null) return provider;
        }

        // Fallback to first available for the type
        var fallback = providers.FirstOrDefault(p => p.NotificationType == notificationType);
        
        return fallback ?? throw new NotSupportedException($"No provider found for {notificationType}");
    }
}

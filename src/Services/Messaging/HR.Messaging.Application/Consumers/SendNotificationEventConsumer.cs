using HR.Messaging.Domain.Enums;
using HR.Messaging.Application.Factories;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.Application.Consumers;

public class SendNotificationEventConsumer : IConsumer<SendNotificationEvent>
{
    private readonly NotificationProviderFactory _providerFactory;
    private readonly ILogger<SendNotificationEventConsumer> _logger;

    public SendNotificationEventConsumer(
        NotificationProviderFactory providerFactory,
        ILogger<SendNotificationEventConsumer> logger)
    {
        _providerFactory = providerFactory;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SendNotificationEvent> context)
    {
        var msg = context.Message;
         
        _logger.LogInformation("Received SendNotificationEvent for {To} (Type: {Type})", msg.To, msg.Type);

        try
        {
           
            if (!Enum.TryParse<NotificationType>(msg.Type, true, out var notificationType))
            {
                _logger.LogWarning("Unsupported notification type: {Type}", msg.Type);
                return;
            }

            
            ProviderType? preferredProvider = null;
            if (!string.IsNullOrEmpty(msg.Provider) && Enum.TryParse<ProviderType>(msg.Provider, true, out var providerType))
            {
                preferredProvider = providerType;
            }

            var provider = _providerFactory.GetProvider(notificationType, preferredProvider);
            
            var success = await provider.SendAsync(msg.To, msg.Subject, msg.Body, msg.Attachments, context.CancellationToken);

            if (success)
            {
                _logger.LogInformation("Notification successfully sent to {To} via {Provider}", msg.To, provider.ProviderType);
            }
            else
            {
                _logger.LogError("Failed to send notification to {To} via {Provider}", msg.To, provider.ProviderType);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while processing SendNotificationEvent for {To}", msg.To);
            throw; 
        }
    }
}

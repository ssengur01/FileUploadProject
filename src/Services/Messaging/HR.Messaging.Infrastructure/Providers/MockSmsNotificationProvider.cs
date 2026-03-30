using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.Infrastructure.Providers;

public class MockSmsNotificationProvider : INotificationProvider
{
    private readonly ILogger<MockSmsNotificationProvider> _logger;

    public MockSmsNotificationProvider(ILogger<MockSmsNotificationProvider> logger)
    {
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.Twilio; // Representing an SMS provider
    public NotificationType NotificationType => NotificationType.Sms;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[MOCK SMS] Sending SMS to {To}. Message: {Body}", to, body);
        return true;
    }
}

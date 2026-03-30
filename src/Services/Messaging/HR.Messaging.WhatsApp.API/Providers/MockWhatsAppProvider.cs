using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.WhatsApp.API.Providers;

/// <summary>
/// Mock WhatsApp provider - WhatsApp Business API entegrasyonu için hazır altyapı.
/// Production'da Meta WhatsApp Business Cloud API ile değiştirilecek.
/// </summary>
public class MockWhatsAppProvider : INotificationProvider
{
    private readonly ILogger<MockWhatsAppProvider> _logger;

    public MockWhatsAppProvider(ILogger<MockWhatsAppProvider> logger)
    {
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.WhatsAppBusiness;
    public NotificationType NotificationType => NotificationType.WhatsApp;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        // await MessageResource.CreateAsync(to: new PhoneNumber(to), from: new PhoneNumber(fromNumber), body: body);
        // Authorization: Bearer {ACCESS_TOKEN}
        return true;
    }
}

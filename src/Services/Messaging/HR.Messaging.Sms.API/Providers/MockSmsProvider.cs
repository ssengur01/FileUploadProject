using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.Sms.API.Providers;

/// <summary>
/// Mock SMS provider - Twilio/Netgsm entegrasyonu için hazır altyapı.
/// Production'da Twilio SDK veya Netgsm HTTP API ile değiştirilecek.
/// </summary>
public class MockSmsProvider : INotificationProvider
{
    private readonly ILogger<MockSmsProvider> _logger;

    public MockSmsProvider(ILogger<MockSmsProvider> logger)
    {
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.Twilio;
    public NotificationType NotificationType => NotificationType.Sms;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[SMS-Mock] Numara: {To} | Mesaj: {Body}", to, body);
        // TODO: Twilio entegrasyonu için buraya Twilio SDK kodu gelecek
        // var client = new TwilioRestClient(accountSid, authToken);
        // await MessageResource.CreateAsync(to: new PhoneNumber(to), from: new PhoneNumber(fromNumber), body: body);
        return true;
    }
}

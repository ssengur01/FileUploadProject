using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.Telegram.API.Providers;

/// <summary>
/// Mock Telegram provider - Telegram Bot API entegrasyonu için hazır altyapı.
/// Production'da Telegram.Bot NuGet paketi ile değiştirilecek.
/// </summary>
public class MockTelegramProvider : INotificationProvider
{
    private readonly ILogger<MockTelegramProvider> _logger;

    public MockTelegramProvider(ILogger<MockTelegramProvider> logger)
    {
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.TelegramBot;
    public NotificationType NotificationType => NotificationType.Telegram;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[Telegram-Mock] ChatId: {To} | Mesaj: {Body}", to, body);
        // TODO: Telegram Bot API entegrasyonu
        // GET https://api.telegram.org/bot{BOT_TOKEN}/sendMessage?chat_id={CHAT_ID}&text={TEXT}
        return true;
    }
}

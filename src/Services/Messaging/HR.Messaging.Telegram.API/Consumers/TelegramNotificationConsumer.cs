using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.Telegram.API.Consumers;

/// <summary>
/// Sadece Type == "Telegram" olan SendNotificationEvent'leri consume eder.
/// </summary>
public class TelegramNotificationConsumer : IConsumer<SendNotificationEvent>
{
    private readonly INotificationProvider _provider;
    private readonly ILogger<TelegramNotificationConsumer> _logger;

    public TelegramNotificationConsumer(
        INotificationProvider provider,
        ILogger<TelegramNotificationConsumer> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SendNotificationEvent> context)
    {
        var msg = context.Message;

        if (!Enum.TryParse<NotificationType>(msg.Type, true, out var type) || type != NotificationType.Telegram)
        {
            _logger.LogDebug("Telegram: Tip {Type} bu servise ait değil, atlanıyor.", msg.Type);
            return;
        }

        _logger.LogInformation("Telegram: Mesaj gönderimi başlatılıyor → ChatId: {To}", msg.To);

        var success = await _provider.SendAsync(msg.To, msg.Subject, msg.Body, msg.Attachments, context.CancellationToken);

        if (success)
            _logger.LogInformation("Telegram: Mesaj başarıyla gönderildi → ChatId: {To}", msg.To);
        else
            _logger.LogError("Telegram: Mesaj gönderilemedi → ChatId: {To}", msg.To);
    }
}

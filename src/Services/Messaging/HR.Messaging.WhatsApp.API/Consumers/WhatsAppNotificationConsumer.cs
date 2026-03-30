using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.WhatsApp.API.Consumers;

/// <summary>
/// Sadece Type == "WhatsApp" olan SendNotificationEvent'leri consume eder.
/// </summary>
public class WhatsAppNotificationConsumer : IConsumer<SendNotificationEvent>
{
    private readonly INotificationProvider _provider;
    private readonly ILogger<WhatsAppNotificationConsumer> _logger;

    public WhatsAppNotificationConsumer(
        INotificationProvider provider,
        ILogger<WhatsAppNotificationConsumer> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SendNotificationEvent> context)
    {
        var msg = context.Message;

        if (!Enum.TryParse<NotificationType>(msg.Type, true, out var type) || type != NotificationType.WhatsApp)
        {
            _logger.LogDebug("WhatsApp: Tip {Type} bu servise ait değil, atlanıyor.", msg.Type);
            return;
        }

        _logger.LogInformation("WhatsApp: Mesaj gönderimi başlatılıyor → {To}", msg.To);

        var success = await _provider.SendAsync(msg.To, msg.Subject, msg.Body, msg.Attachments, context.CancellationToken);

        if (success)
            _logger.LogInformation("WhatsApp: Mesaj başarıyla gönderildi → {To}", msg.To);
        else
            _logger.LogError("WhatsApp: Mesaj gönderilemedi → {To}", msg.To);
    }
}

using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.Sms.API.Consumers;

/// <summary>
/// Sadece Type == "Sms" olan SendNotificationEvent'leri consume eder.
/// </summary>
public class SmsNotificationConsumer : IConsumer<SendNotificationEvent>
{
    private readonly INotificationProvider _provider;
    private readonly ILogger<SmsNotificationConsumer> _logger;

    public SmsNotificationConsumer(
        INotificationProvider provider,
        ILogger<SmsNotificationConsumer> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SendNotificationEvent> context)
    {
        var msg = context.Message;

        if (!Enum.TryParse<NotificationType>(msg.Type, true, out var type) || type != NotificationType.Sms)
        {
            _logger.LogDebug("SMS: Tip {Type} bu servise ait değil, atlanıyor.", msg.Type);
            return;
        }

        _logger.LogInformation("SMS: Mesaj gönderimi başlatılıyor → {To}", msg.To);

        var success = await _provider.SendAsync(msg.To, msg.Subject, msg.Body, msg.Attachments, context.CancellationToken);

        if (success)
            _logger.LogInformation("SMS: Mesaj başarıyla gönderildi → {To}", msg.To);
        else
            _logger.LogError("SMS: Mesaj gönderilemedi → {To}", msg.To);
    }
}

using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Messaging.Gmail.API.Consumers;


public class GmailNotificationConsumer : IConsumer<SendNotificationEvent>
{
    private readonly INotificationProvider _provider;
    private readonly ILogger<GmailNotificationConsumer> _logger;

    public GmailNotificationConsumer(
        INotificationProvider provider,
        ILogger<GmailNotificationConsumer> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SendNotificationEvent> context)
    {
        var msg = context.Message;

     
        if (!Enum.TryParse<NotificationType>(msg.Type, true, out var type) || type != NotificationType.Email)
        {
            _logger.LogDebug("Gmail: Tip {Type} bu servise ait değil, atlanıyor.", msg.Type);
            return;
        }

        _logger.LogInformation("Gmail: E-posta gönderimi başlatılıyor → {To} | Konu: {Subject}", msg.To, msg.Subject);

        var success = await _provider.SendAsync(msg.To, msg.Subject, msg.Body, msg.Attachments, context.CancellationToken);

        if (success)
            _logger.LogInformation("Gmail: E-posta başarıyla gönderildi → {To}", msg.To);
        else
            _logger.LogError("Gmail: E-posta gönderilemedi → {To}", msg.To);
    }
}

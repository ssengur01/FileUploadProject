using HR.Notification.Application.Interfaces;
using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Notification.Application.Consumers;


public class BlockchainConfirmedEventConsumer : IConsumer<BlockchainConfirmedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<BlockchainConfirmedEventConsumer> _logger;

    public BlockchainConfirmedEventConsumer(INotificationService notificationService, ILogger<BlockchainConfirmedEventConsumer> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BlockchainConfirmedEvent> context)
    {
        var msg = context.Message;
        _logger.LogInformation("BlockchainConfirmedEvent alındı. UniqueId: {UniqueId}, UserId: {UserId}", msg.UniqueId, msg.UserId);

        var message = $"Dosyanız (ID: {msg.UniqueId}) başarıyla blockchain üzerine kaydedildi ve onaylandı.";
        
        var data = new
        {
            msg.FileId,
            msg.UniqueId,
            msg.TxId,
            msg.ConfirmedAt,
            msg.Status
        };

        await _notificationService.SendNotificationToUserAsync(msg.UserId, message, data);
        
        _logger.LogInformation("Kullanıcıya bildirim gönderildi. UserId: {UserId}", msg.UserId);
    }
}

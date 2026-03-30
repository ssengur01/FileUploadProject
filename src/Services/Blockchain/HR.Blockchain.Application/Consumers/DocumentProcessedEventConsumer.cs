using HR.Blockchain.Domain.Interfaces;
using HR.Shared.Contracts.Events;
using HR.Shared.Messaging.Abstractions;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Blockchain.Application.Consumers;

public class DocumentProcessedEventConsumer : IConsumer<DocumentProcessedEvent>
{
    private readonly IBlockchainEngine _blockchainEngine;
    private readonly IEventBus _eventBus;
    private readonly ILogger<DocumentProcessedEventConsumer> _logger;

    public DocumentProcessedEventConsumer(
        IBlockchainEngine blockchainEngine,
        IEventBus eventBus,
        ILogger<DocumentProcessedEventConsumer> logger)
    {
        _blockchainEngine = blockchainEngine;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<DocumentProcessedEvent> context)
    {
        var msg = context.Message;
        
        _logger.LogInformation("DocumentProcessedEvent alındı. UniqueId: {UniqueId}", msg.UniqueId);

        try
        {
            var txId = await _blockchainEngine.RecordHashAsync(msg.UniqueId, msg.FileHash, msg.CreatedAt);

            var confirmedEvent = new BlockchainConfirmedEvent(
                msg.FileId,
                msg.UserId,
                msg.UniqueId,
                txId,
                "confirmed",
                DateTime.UtcNow);

            await _eventBus.PublishAsync(confirmedEvent);
            
            _logger.LogInformation("Blockchain kaydı tamamlandı ve onay fırlatıldı. TxId: {TxId}", txId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Blockchain kaydı sırasında hata oluştu. UniqueId: {UniqueId}", msg.UniqueId);
        }
    }
}

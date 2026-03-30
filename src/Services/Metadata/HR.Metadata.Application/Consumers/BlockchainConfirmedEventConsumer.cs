using System.Linq.Expressions;
using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Application.Consumers;

/// <summary>
/// Blockchain servisinden gelen onay mesajını dinler ve 
/// Metadata DB + ElasticSearch'ü günceller.
/// </summary>
public class BlockchainConfirmedEventConsumer : IConsumer<BlockchainConfirmedEvent>
{
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IElasticSearchService _elasticSearch;
    private readonly ILogger<BlockchainConfirmedEventConsumer> _logger;

    public BlockchainConfirmedEventConsumer(
        IGenericRepository<PdfMetadata> metadataRepository,
        IUnitOfWork unitOfWork,
        IElasticSearchService elasticSearch,
        ILogger<BlockchainConfirmedEventConsumer> logger)
    {
        _metadataRepository = metadataRepository;
        _unitOfWork = unitOfWork;
        _elasticSearch = elasticSearch;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BlockchainConfirmedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        _logger.LogInformation("BlockchainConfirmedEvent alındı. UniqueId: {UniqueId}, TxId: {TxId}", 
            msg.UniqueId, msg.TxId);

        var metadataResults = await _metadataRepository.FindAsync(m => m.UniqueId == msg.UniqueId, ct);
        var metadata = metadataResults.FirstOrDefault();

        if (metadata == null)
        {
            _logger.LogError("Blockchain onayı gelen döküman bulunamadı. UniqueId: {UniqueId}", msg.UniqueId);
            return;
        }

        // 1. PostgreSQL Güncelle
        metadata.BlockchainStatus = msg.Status;
        metadata.BlockchainTxId = msg.TxId;
        metadata.BlockchainConfirmedAt = msg.ConfirmedAt;

        await _metadataRepository.UpdateAsync(metadata, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // 2. ElasticSearch Güncelle (tüm sayfalar için status güncelle)
        await _elasticSearch.UpdateBlockchainStatusAsync(msg.UniqueId, msg.Status, msg.TxId, ct);
        
        _logger.LogInformation("Metadata Blockchain durumu (DB + ES) güncellendi. UniqueId: {UniqueId}", metadata.UniqueId);
    }
}

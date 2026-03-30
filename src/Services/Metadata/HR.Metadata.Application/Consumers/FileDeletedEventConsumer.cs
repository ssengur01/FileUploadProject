using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Application.Consumers;

public class FileDeletedEventConsumer : IConsumer<FileDeletedEvent>
{
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IElasticSearchService _elasticSearch;
    private readonly ILogger<FileDeletedEventConsumer> _logger;

    public FileDeletedEventConsumer(
        IGenericRepository<PdfMetadata> metadataRepository,
        IUnitOfWork unitOfWork,
        IElasticSearchService elasticSearch,
        ILogger<FileDeletedEventConsumer> logger)
    {
        _metadataRepository = metadataRepository;
        _unitOfWork = unitOfWork;
        _elasticSearch = elasticSearch;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileDeletedEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("FileDeletedEvent alındı. FileId: {FileId}, UniqueId: {UniqueId}", 
            message.FileId, message.UniqueId);

        try
        {
            // 1. PostgreSQL'den Soft Delete
            var records = await _metadataRepository.FindAsync(p => p.UniqueId == message.UniqueId);
            
            foreach (var record in records)
            {
                await _metadataRepository.DeleteAsync(record);
            }
            
            if (records.Any())
            {
                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation("Veritabanından {Count} metadata kaydı silindi. UniqueId: {UniqueId}", 
                    records.Count, message.UniqueId);
            }

            // 2. ElasticSearch'ten Hard Delete (Tüm sayfaları temizle)
            await _elasticSearch.DeleteDocumentAsync(message.UniqueId);

            _logger.LogInformation("Metadata ve ElasticSearch temizlik işlemi tamamlandı. UniqueId: {UniqueId}", message.UniqueId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FileDeletedEvent işlenirken hata oluştu. UniqueId: {UniqueId}", message.UniqueId);
            throw; // Tekrar denenmesi için fırlat
        }
    }
}

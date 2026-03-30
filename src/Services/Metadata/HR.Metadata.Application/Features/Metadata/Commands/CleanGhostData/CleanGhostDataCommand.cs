using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Application.Features.Metadata.Commands.CleanGhostData;

public record CleanGhostDataCommand(List<string> ValidUniqueIds) : IRequest<Result>;

public class CleanGhostDataCommandHandler : IRequestHandler<CleanGhostDataCommand, Result>
{
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IElasticSearchService _elasticSearch;
    private readonly ILogger<CleanGhostDataCommandHandler> _logger;

    public CleanGhostDataCommandHandler(
        IGenericRepository<PdfMetadata> metadataRepository,
        IUnitOfWork unitOfWork,
        IElasticSearchService elasticSearch,
        ILogger<CleanGhostDataCommandHandler> logger)
    {
        _metadataRepository = metadataRepository;
        _unitOfWork = unitOfWork;
        _elasticSearch = elasticSearch;
        _logger = logger;
    }

    public async Task<Result> Handle(CleanGhostDataCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var validUniqueIds = request.ValidUniqueIds ?? new List<string>();

            // 1. PostgreSQL'den Bul ve Sil
            var allRecords = await _metadataRepository.GetAllAsync(cancellationToken);
            var recordsToDelete = allRecords.Where(r => !validUniqueIds.Contains(r.UniqueId)).ToList();

            foreach (var record in recordsToDelete)
            {
                 await _metadataRepository.DeleteAsync(record, cancellationToken);
            }
            
            if (recordsToDelete.Any())
            {
               await _unitOfWork.SaveChangesAsync(cancellationToken);
               _logger.LogInformation("Veritabanından {Count} adet hayalet metadata kaydı silindi.", recordsToDelete.Count);
            }

            // 2. ElasticSearch'ten Doğrudan Orphaned Sil
            long esDeletedCount = await _elasticSearch.DeleteOrphanedDocumentsAsync(validUniqueIds, cancellationToken);

            return Result.Success($"Başarıyla temizlendi. DB'den {recordsToDelete.Count} kayıt, ES'ten {esDeletedCount} sayfa silindi.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hayalet veriler temizlenirken hata oluştu.");
            return Result.Failure("Temizleme işlemi sırasında bir hata oluştu.");
        }
    }
}

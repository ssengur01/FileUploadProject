using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Application.Features.Metadata.Commands.SyncMetadata;

public class SyncMetadataCommandHandler : IRequestHandler<SyncMetadataCommand, Result<string>>
{
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IElasticSearchService _elasticSearch;
    private readonly IMinioDownloadService _minioDownload;
    private readonly IPdfExtractorService _pdfExtractor;
    private readonly ILogger<SyncMetadataCommandHandler> _logger;

    public SyncMetadataCommandHandler(
        IGenericRepository<PdfMetadata> metadataRepository,
        IElasticSearchService elasticSearch,
        IMinioDownloadService minioDownload,
        IPdfExtractorService pdfExtractor,
        ILogger<SyncMetadataCommandHandler> logger)
    {
        _metadataRepository = metadataRepository;
        _elasticSearch = elasticSearch;
        _minioDownload = minioDownload;
        _pdfExtractor = pdfExtractor;
        _logger = logger;
    }

    public async Task<Result<string>> Handle(SyncMetadataCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("SyncMetadata | {UserId} için tam içerikli (OCR) senkronizasyon başlatılıyor...", request.UserId);

        var userMetadatas = await _metadataRepository.FindAsync(m => m.UserId == request.UserId, cancellationToken);
        
        if (!userMetadatas.Any())
        {
            return Result<string>.Success("Senkronize edilecek kayıt bulunamadı.");
        }

        int syncedCount = 0;
        foreach (var metadata in userMetadatas)
        {
            try
            {
                _logger.LogInformation("SyncMetadata | {FileName} indiriliyor ve içerik çıkarılıyor...", metadata.FileName);

                // 1. MinIO'dan indir
                var pdfBytes = await _minioDownload.DownloadAsBytesAsync(metadata.MinioObjectUrl, cancellationToken);

                // 2. Metni çıkar
                var extractResult = _pdfExtractor.Extract(pdfBytes);

                // 3. Her sayfayı ES'e indexle
                foreach (var page in extractResult.Pages)
                {
                    var esDoc = new ElasticDocumentDto
                    {
                        FileId = metadata.FileId,
                        UniqueId = metadata.UniqueId,
                        UserId = metadata.UserId,
                        FileName = metadata.FileName,
                        Author = metadata.Author,
                        Title = metadata.Title,
                        Subject = metadata.Subject,
                        PageCount = metadata.PageCount,
                        FileSizeBytes = metadata.FileSizeBytes,
                        FileHash = metadata.FileHash,
                        BlockchainStatus = metadata.BlockchainStatus,
                        Content = page.Content,
                        PageNumber = page.PageNumber,
                        Tags = metadata.Tags,
                        UploadedAt = metadata.CreatedAt
                    };

                    await _elasticSearch.IndexDocumentAsync(esDoc, cancellationToken);
                }
                syncedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SyncMetadata | {FileName} işlenirken hata oluştu.", metadata.FileName);
            }
        }

        await _elasticSearch.RefreshIndexAsync(cancellationToken);
        _logger.LogInformation("SyncMetadata | {Count} döküman tam içerikleriyle ES'e aktarıldı.", syncedCount);
        return Result<string>.Success($"{syncedCount} belge tam içerikleriyle senkronize edildi.");
    }
}

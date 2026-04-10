using HR.Metadata.Application.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Core.Interfaces;
using HR.Metadata.Domain.Entities;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Summary;

public class GetDocumentSummaryQueryHandler : IRequestHandler<GetDocumentSummaryQuery, Result<string>>
{
    private readonly IElasticSearchService _elasticSearchService;
    private readonly ITaggingService _taggingService;
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GetDocumentSummaryQueryHandler(
        IElasticSearchService elasticSearchService, 
        ITaggingService taggingService,
        IGenericRepository<PdfMetadata> metadataRepository,
        IUnitOfWork unitOfWork)
    {
        _elasticSearchService = elasticSearchService;
        _taggingService = taggingService;
        _metadataRepository = metadataRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<string>> Handle(GetDocumentSummaryQuery request, CancellationToken cancellationToken)
    {
        // 1. Check DB Cache First
        var metadataList = await _metadataRepository.FindAsync(m => m.UniqueId == request.UniqueId, cancellationToken);
        var metadata = metadataList.FirstOrDefault();
        if (metadata != null && !string.IsNullOrWhiteSpace(metadata.Summary))
        {
            return Result<string>.Success(metadata.Summary);
        }

        // 2. ElasticSearch'ten dokümanın tüm sayfalarının metnini al
        var documentText = await _elasticSearchService.GetDocumentTextAsync(request.UniqueId, cancellationToken);

        if (string.IsNullOrWhiteSpace(documentText))
        {
            return Result<string>.Failure("Doküman metni bulunamadı veya okunamadı.");
        }

        // 3. Gemini AI'a göndererek özet oluştur
        string summary;
        try 
        {
            summary = await _taggingService.GenerateSummaryAsync(documentText);
            
            // Eğer AI "hata" içeren bir string döndüyse fallback'e düşelim (Bazı implementasyonlar catch yerine string döner)
            if (summary.Contains("hata oluştu") || summary.Contains("teknik bir sorun") || summary.Contains("limit") || summary.Contains("engellendi"))
            {
                throw new Exception("AI Servis hatası: " + summary);
            }
        }
        catch (Exception ex)
        {
            // --- PROFESYONEL FALLBACK ---
            // AI çalışmazsa dökümanın başından bir kesit sunalım.
            var preview = documentText.Length > 300 ? documentText[..300] + "..." : documentText;
            summary = "[Otomatik Önizleme] " + preview;
        }

        // 4. Save to DB Cache if successful and NOT a fallback
        if (metadata != null && !summary.StartsWith("[Otomatik Önizleme]"))
        {
            metadata.Summary = summary;
            await _metadataRepository.UpdateAsync(metadata, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<string>.Success(summary);
    }
}

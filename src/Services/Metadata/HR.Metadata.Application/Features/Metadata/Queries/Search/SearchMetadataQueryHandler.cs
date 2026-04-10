using HR.Metadata.Application.DTOs;
using HR.Metadata.Application.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Search;

public class SearchMetadataQueryHandler : IRequestHandler<SearchMetadataQuery, Result<List<ElasticSearchResultDto>>>
{
    private readonly IElasticSearchService _elasticSearch;
    private readonly IMediator _mediator;

    public SearchMetadataQueryHandler(IElasticSearchService elasticSearch, IMediator mediator)
    {
        _elasticSearch = elasticSearch;
        _mediator = mediator;
    }

    public async Task<Result<List<ElasticSearchResultDto>>> Handle(SearchMetadataQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            return Result<List<ElasticSearchResultDto>>.Failure("Arama terimi boş olamaz.");

        var results = await _elasticSearch.SearchAsync(request.Query, request.Take, request.UserId, cancellationToken);

        // --- AKILLI SENKRONİZASYON ---
        // Eğer arama sonucu boşsa ve kullanıcı login ise, PostgreSQL'den veri çekip ES'i besleyelim (Sadece ilk sefer için)
        if (results.Count == 0 && request.UserId.HasValue)
        {
            // Senkronizasyonu tetikle
            await _mediator.Send(new Commands.SyncMetadata.SyncMetadataCommand(request.UserId.Value), cancellationToken);
            
            // Senkronizasyondan sonra tekrar ara
            results = await _elasticSearch.SearchAsync(request.Query, request.Take, request.UserId, cancellationToken);
        }

        return Result<List<ElasticSearchResultDto>>.Success(results);
    }
}

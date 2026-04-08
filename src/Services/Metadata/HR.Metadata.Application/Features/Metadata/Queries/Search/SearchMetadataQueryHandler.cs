using HR.Metadata.Application.DTOs;
using HR.Metadata.Application.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Search;

public class SearchMetadataQueryHandler : IRequestHandler<SearchMetadataQuery, Result<List<ElasticSearchResultDto>>>
{
    private readonly IElasticSearchService _elasticSearch;

    public SearchMetadataQueryHandler(IElasticSearchService elasticSearch)
    {
        _elasticSearch = elasticSearch;
    }

    public async Task<Result<List<ElasticSearchResultDto>>> Handle(SearchMetadataQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            return Result<List<ElasticSearchResultDto>>.Failure("Arama terimi boş olamaz.");

        var results = await _elasticSearch.SearchAsync(request.Query, request.Take, request.UserId, cancellationToken);
        return Result<List<ElasticSearchResultDto>>.Success(results);
    }
}

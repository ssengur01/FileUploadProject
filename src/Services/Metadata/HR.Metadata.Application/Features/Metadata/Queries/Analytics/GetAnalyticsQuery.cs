using HR.Metadata.Application.Interfaces;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Analytics;

public class GetAnalyticsQuery : IRequest<DashboardAnalyticsDto>
{
}

public class GetAnalyticsQueryHandler : IRequestHandler<GetAnalyticsQuery, DashboardAnalyticsDto>
{
    private readonly IElasticSearchService _elasticSearchService;

    public GetAnalyticsQueryHandler(IElasticSearchService elasticSearchService)
    {
        _elasticSearchService = elasticSearchService;
    }

    public async Task<DashboardAnalyticsDto> Handle(GetAnalyticsQuery request, CancellationToken cancellationToken)
    {
        return await _elasticSearchService.GetAnalyticsAsync(cancellationToken);
    }
}

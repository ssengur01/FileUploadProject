using HR.Metadata.Application.Interfaces;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Analytics;

public class GetAnalyticsQuery : IRequest<DashboardAnalyticsDto>
{
    public Guid? UserId { get; set; }

    public GetAnalyticsQuery(Guid? userId = null)
    {
        UserId = userId;
    }
}

public class GetAnalyticsQueryHandler : IRequestHandler<GetAnalyticsQuery, DashboardAnalyticsDto>
{
    private readonly IElasticSearchService _elasticSearchService;
    private readonly IMediator _mediator;

    public GetAnalyticsQueryHandler(IElasticSearchService elasticSearchService, IMediator mediator)
    {
        _elasticSearchService = elasticSearchService;
        _mediator = mediator;
    }

    public async Task<DashboardAnalyticsDto> Handle(GetAnalyticsQuery request, CancellationToken cancellationToken)
    {
        var analytics = await _elasticSearchService.GetAnalyticsAsync(request.UserId, cancellationToken);

        // --- AKILLI SENKRONİZASYON ---
        // Eğer ES'te veri yoksa ama kullanıcı login ise, PostgreSQL'den veri çekip ES'i besleyelim.
        if (request.UserId.HasValue && 
            (analytics.TagDistribution == null || analytics.TagDistribution.Count == 0) &&
            (analytics.MonthlyTrends == null || analytics.MonthlyTrends.Count == 0))
        {
            // Senkronizasyonu tetikle (Kullanıcının verilerini Postgres'ten ES'e aktar)
            await _mediator.Send(new Commands.SyncMetadata.SyncMetadataCommand(request.UserId.Value), cancellationToken);
            
            // Senkronizasyondan sonra veriyi tekrar çek
            analytics = await _elasticSearchService.GetAnalyticsAsync(request.UserId, cancellationToken);
        }

        return analytics;
    }
}

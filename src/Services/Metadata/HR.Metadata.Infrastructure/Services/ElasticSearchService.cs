using HR.Metadata.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Nest;
using ElasticDocumentDto = HR.Metadata.Application.Interfaces.ElasticDocumentDto;

namespace HR.Metadata.Infrastructure.Services;

/// <summary>
/// NEST (ElasticSearch 7.x) istemcisi üzerinden belge indexleme ve arama yapar.
/// Index adı: hr-pdf-metadata
/// </summary>
public class ElasticSearchService : IElasticSearchService
{
    private readonly IElasticClient _client;
    private readonly ILogger<ElasticSearchService> _logger;
    private const string IndexName = "hr-pdf-metadata";

    public ElasticSearchService(IElasticClient client, ILogger<ElasticSearchService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task EnsureIndexAsync(CancellationToken cancellationToken = default)
    {
        var existsResponse = await _client.Indices.ExistsAsync(IndexName, ct: cancellationToken);
        if (!existsResponse.Exists)
        {
            var createResponse = await _client.Indices.CreateAsync(IndexName, c => c
                .Map<ElasticDocumentDto>(m => m
                    .AutoMap()
                    .Properties(p => p
                        .Keyword(k => k.Name(n => n.UniqueId))
                        .Keyword(k => k.Name(n => n.FileHash))
                        .Keyword(k => k.Name(n => n.BlockchainStatus))
                        .Keyword(k => k.Name(n => n.Tags))
                        .Text(t => t
                            .Name(n => n.FileName)
                            .Fields(f => f.Keyword(k => k.Name("keyword")))
                        )
                        .Text(t => t
                            .Name(n => n.Author)
                            .Fields(f => f.Keyword(k => k.Name("keyword")))
                        )
                        .Text(t => t
                            .Name(n => n.Title)
                            .Fields(f => f.Keyword(k => k.Name("keyword")))
                        )
                        .Text(t => t
                            .Name(n => n.Content)
                            .TermVector(TermVectorOption.WithPositionsOffsets) // Hızlı highlight için
                            .Analyzer("standard")
                        )
                    )
                ), cancellationToken);

            if (!createResponse.IsValid)
            {
                _logger.LogError("ElasticSearch index oluşturma hatası: {Error}", createResponse.OriginalException?.Message);
            }
            else
            {
                _logger.LogInformation("ElasticSearch index '{IndexName}' başarıyla oluşturuldu.", IndexName);
            }
        }
    }

    public async Task RefreshIndexAsync(CancellationToken cancellationToken = default)
    {
        await _client.Indices.RefreshAsync(IndexName, ct: cancellationToken);
    }

    public async Task IndexDocumentAsync(ElasticDocumentDto document, CancellationToken cancellationToken = default)
    {
        // Sayfa bazlı unique ID: DOC-ID-PageNumber
        var documentId = $"{document.UniqueId}-{document.PageNumber}";

        var response = await _client.IndexAsync(document, idx => idx
            .Index(IndexName)
            .Id(documentId), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("ElasticSearch index hatası. UniqueId: {UniqueId}, Hata: {Error}",
                document.UniqueId, response.OriginalException?.Message);
        }
    }

    public async Task<List<ElasticSearchResultDto>> SearchAsync(string query, int take = 20, Guid? userId = null, CancellationToken cancellationToken = default)
    {
        if (userId == null) 
        {
            _logger.LogWarning("SearchAsync called with null userId. Returning empty results.");
            return new List<ElasticSearchResultDto>();
        }

        var userIdStr = userId.Value.ToString().ToLower();
        _logger.LogInformation("ElasticSearch SearchAsync | Query: {Query}, UserId: {UserId}", query, userIdStr);

        var response = await _client.SearchAsync<ElasticDocumentDto>(s => s
            .Index(IndexName)
            .Size(take)
            .Query(q => q
                .Bool(b => b
                    .Must(m => m
                        .Bool(innerBool => innerBool
                            .Should(
                                // 1. Kısmi aramalar ve büyük/küçük harf duyarsız genel arama (Dosya adı, içerik vb. için)
                                bs => bs.QueryString(qs => qs
                                    .Fields(f => f
                                        .Field(d => d.FileName, boost: 2)
                                        .Field(d => d.Author, boost: 1.5)
                                        .Field(d => d.Title, boost: 1.5)
                                        .Field(d => d.Subject)
                                        .Field(d => d.Content))
                                    .Query($"*{query}*")
                                    .AnalyzeWildcard(true)
                                ),
                                // 2. Kısmi kelime eşleşmeleri (Daha doğal bir metin araması için)
                                bs => bs.MultiMatch(m => m
                                    .Fields(f => f
                                        .Field(d => d.FileName, boost: 2)
                                        .Field(d => d.Author, boost: 1.5)
                                        .Field(d => d.Title, boost: 1.5)
                                        .Field(d => d.Subject)
                                        .Field(d => d.Content))
                                    .Query(query)
                                    .Type(TextQueryType.PhrasePrefix)
                                ),
                                // 3. UniqueId için özel Case-Insensitive eşleşme (keyword alanı olduğu için)
                                bs => bs.Wildcard(w => w
                                    .Field(d => d.UniqueId)
                                    .Value($"*{query}*")
                                    .CaseInsensitive(true)
                                    .Boost(3)
                                )
                            )
                            .MinimumShouldMatch(1)
                        )
                    )
                    .Filter(f => f.Term(t => t.Field("userId").Value(userIdStr)))
                ))
            .Highlight(h => h
                .PreTags("<em style='color: var(--accent); font-weight: bold;'>")
                .PostTags("</em>")
                .Encoder(HighlighterEncoder.Html)
                .Fields(
                    f => f.Field(d => d.Content)
                        .Type(HighlighterType.Unified) // Büyük dökümanlar için en iyisi
                        .FragmentSize(150)
                        .NumberOfFragments(3)
                        .BoundaryScanner(BoundaryScanner.Sentence),
                    f => f.Field(d => d.FileName).Type(HighlighterType.Unified),
                    f => f.Field(d => d.Author).Type(HighlighterType.Unified)
                )), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("ElasticSearch arama hatası: {Error}", response.OriginalException?.Message);
            return new List<ElasticSearchResultDto>();
        }

        _logger.LogInformation("ElasticSearch SearchAsync | Hits found: {Count}", response.Hits.Count);

        return response.Hits.Select(hit => new ElasticSearchResultDto
        {
            Document = hit.Source,
            Highlights = hit.Highlight.Values.SelectMany(v => v).ToList()
        }).ToList();
    }

    public async Task<ElasticDocumentDto?> GetByUniqueIdAsync(string uniqueId, CancellationToken cancellationToken = default)
    {
        var response = await _client.GetAsync<ElasticDocumentDto>(uniqueId, g => g.Index(IndexName), cancellationToken);
        return response.Found ? response.Source : null;
    }

    public async Task<string> GetDocumentTextAsync(string uniqueId, CancellationToken cancellationToken = default)
    {
        var response = await _client.SearchAsync<ElasticDocumentDto>(s => s
            .Index(IndexName)
            .Size(500) // 500 sayfaya kadar destekle
            .Query(q => q
                .Term(t => t.Field(f => f.UniqueId).Value(uniqueId))
            )
            .Sort(srt => srt.Ascending(p => p.PageNumber))
            , cancellationToken);

        if (!response.IsValid || !response.Documents.Any())
        {
            _logger.LogWarning("AI Özetleme için metin bulunamadı. UniqueId: {UniqueId}", uniqueId);
            return string.Empty;
        }

        // Tüm sayfaların içeriğini birleştir
        var fullText = string.Join("\n\n", response.Documents.Select(d => d.Content));
        return fullText;
    }

    public async Task DeleteDocumentAsync(string uniqueId, CancellationToken cancellationToken = default)
    {
        var response = await _client.DeleteByQueryAsync<ElasticDocumentDto>(d => d
            .Index(IndexName)
            .Query(q => q
                .Term(t => t.Field(f => f.UniqueId).Value(uniqueId))
            ), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("ElasticSearch doküman silme hatası. UniqueId: {UniqueId}, Hata: {Error}", 
                uniqueId, response.OriginalException?.Message);
        }
        else
        {
            _logger.LogInformation("ElasticSearch'ten {DeletedCount} sayfa silindi. UniqueId: {UniqueId}", 
                response.Deleted, uniqueId);
        }
    }

    public async Task<long> DeleteOrphanedDocumentsAsync(List<string> validUniqueIds, CancellationToken cancellationToken = default)
    {
        if (validUniqueIds == null || !validUniqueIds.Any())
        {
            // Hiç geçerli dosya yoksa (kullanıcı her şeyi silmişse), ES'teki her şeyi sil.
            var matchAllResponse = await _client.DeleteByQueryAsync<ElasticDocumentDto>(d => d
                .Index(IndexName)
                .Query(q => q.MatchAll()), cancellationToken);

            if (!matchAllResponse.IsValid)
            {
                _logger.LogError("ElasticSearch tüm verileri silme hatası: {Error}", matchAllResponse.OriginalException?.Message);
                return 0;
            }

            _logger.LogInformation("ElasticSearch'ten {DeletedCount} hayalet sayfa (TÜMÜ) silindi.", matchAllResponse.Deleted);
            return matchAllResponse.Deleted;
        }

        var response = await _client.DeleteByQueryAsync<ElasticDocumentDto>(d => d
            .Index(IndexName)
            .Query(q => !q
                .Terms(t => t.Field(f => f.UniqueId).Terms(validUniqueIds))
            ), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("ElasticSearch hayalet veri silme hatası: {Error}", response.OriginalException?.Message);
            return 0;
        }

        _logger.LogInformation("ElasticSearch'ten {DeletedCount} hayalet sayfa başarıyla silindi.", response.Deleted);
        return response.Deleted;
    }

    public async Task UpdateBlockchainStatusAsync(string uniqueId, string status, string txId, CancellationToken cancellationToken = default)
    {
        var response = await _client.UpdateByQueryAsync<ElasticDocumentDto>(u => u
            .Index(IndexName)
            .Query(q => q.Term(t => t.Field(f => f.UniqueId).Value(uniqueId)))
            .Script(s => s
                .Source("ctx._source.blockchainStatus = params.status; ctx._source.blockchainTxId = params.txId")
                .Params(p => p
                    .Add("status", status)
                    .Add("txId", txId)
                )
            ), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("ElasticSearch blockchain durum güncelleme hatası. UniqueId: {UniqueId}, Hata: {Error}",
                uniqueId, response.OriginalException?.Message);
        }
    }

    public async Task<DashboardAnalyticsDto> GetAnalyticsAsync(Guid? userId = null, CancellationToken cancellationToken = default)
    {
        if (userId == null) 
        {
            _logger.LogWarning("GetAnalyticsAsync called with null userId. Returning empty results.");
            return new DashboardAnalyticsDto();
        }

        var userIdStr = userId.Value.ToString().ToLower();
        _logger.LogInformation("ElasticSearch GetAnalyticsAsync | UserId: {UserId}", userIdStr);

        var result = new DashboardAnalyticsDto();

        var response = await _client.SearchAsync<ElasticDocumentDto>(s => s
            .Index(IndexName)
            .Size(0) // Veri çekme, sadece aggregation
            .Query(q => q
                .Bool(b => b
                    .Must(m => m.Term(t => t.Field(f => f.PageNumber).Value(1))) // Sadece ilk sayfaları say (1 döküman = 1 sayım)
                    .Filter(f => f.Term(t => t.Field("userId").Value(userIdStr)))
                )
            )
            .Aggregations(a => a
                .Terms("tags_distribution", t => t
                    .Field(f => f.Tags)
                    .Size(10)
                )
                .DateHistogram("upload_trends", d => d
                    .Field(f => f.UploadedAt)
                    .CalendarInterval(DateInterval.Day)
                    .Format("yyyy-MM-dd")
                    .MinimumDocumentCount(0)
                )
            ), cancellationToken);

        if (!response.IsValid)
        {
            _logger.LogError("Analytics aggregation hatası: {Error}", response.OriginalException?.Message);
            return result;
        }

        _logger.LogInformation("ElasticSearch GetAnalyticsAsync | Success. Total Pages (First): {Count}", response.Total);

        // 1. Tag Dağılımı
        var tagBuckets = response.Aggregations.Terms("tags_distribution");
        foreach (var bucket in tagBuckets.Buckets)
        {
            result.TagDistribution[bucket.Key] = bucket.DocCount ?? 0;
        }

        // 2. Zaman Trendi
        var trendBuckets = response.Aggregations.DateHistogram("upload_trends");
        foreach (var bucket in trendBuckets.Buckets)
        {
            result.MonthlyTrends.Add(new MonthlyTrendDto
            {
                Date = bucket.KeyAsString,
                Count = bucket.DocCount ?? 0
            });
        }

        return result;
    }

    public async Task<long> GetDocumentCountAsync(CancellationToken cancellationToken = default)
    {
        var response = await _client.CountAsync<ElasticDocumentDto>(c => c.Index(IndexName), cancellationToken);
        return response.IsValid ? response.Count : 0;
    }
}

using System.Collections.Generic;

namespace HR.Metadata.Application.Interfaces;

/// <summary>
/// ElasticSearch indexleme ve arama işlemleri için soyutlama.
/// Infrastructure'dan bağımsız, test edilebilir bir arayüz sunar.
/// </summary>
public interface IElasticSearchService
{
    /// <summary>Index oluşturur ve mapping ayarlarını yapar.</summary>
    Task EnsureIndexAsync(CancellationToken cancellationToken = default);

    /// <summary>Index'i yenileyerek yeni eklenen belgelerin hemen aranabilir olmasını sağlar.</summary>
    Task RefreshIndexAsync(CancellationToken cancellationToken = default);

    /// <summary>PDF metadata'sını belirtilen index'e kaydeder.</summary>
    Task IndexDocumentAsync(ElasticDocumentDto document, CancellationToken cancellationToken = default);

    /// <summary>Full-text arama — content, fileName, author, title ve uniqueId üzerinde çalışır.</summary>
    Task<List<ElasticSearchResultDto>> SearchAsync(string query, int take = 20, Guid? userId = null, CancellationToken cancellationToken = default);

    /// <summary>UniqueId'ye göre tek belge getirir.</summary>
    Task<ElasticDocumentDto?> GetByUniqueIdAsync(string uniqueId, CancellationToken cancellationToken = default);

    /// <summary>UniqueId'ye ait tüm sayfaların içeriğini birleştirip döndürür (AI Özetleme için).</summary>
    Task<string> GetDocumentTextAsync(string uniqueId, CancellationToken cancellationToken = default);

    /// <summary>UniqueId'ye ait tüm dokümanları (sayfaları) ElasticSearch'ten siler.</summary>
    Task DeleteDocumentAsync(string uniqueId, CancellationToken cancellationToken = default);

    /// <summary>Geçerli listesinde olmayan tüm (öksüz) belgeleri ElasticSearch'ten siler.</summary>
    Task<long> DeleteOrphanedDocumentsAsync(List<string> validUniqueIds, CancellationToken cancellationToken = default);

    /// <summary>UniqueId'ye ait tüm dökümanların (sayfaların) blockchain durumunu günceller.</summary>
    Task UpdateBlockchainStatusAsync(string uniqueId, string status, string txId, CancellationToken cancellationToken = default);

    /// <summary>Etiket dağılımı (Pie Chart) ve yükleme trendleri (Line Chart) verilerini döner.</summary>
    Task<DashboardAnalyticsDto> GetAnalyticsAsync(Guid? userId = null, CancellationToken cancellationToken = default);

    /// <summary>ElasticSearch'teki mevcut doküman sayısını döner.</summary>
    Task<long> GetDocumentCountAsync(CancellationToken cancellationToken = default);
}

public class DashboardAnalyticsDto
{
    public Dictionary<string, long> TagDistribution { get; set; } = new();
    public List<MonthlyTrendDto> MonthlyTrends { get; set; } = new();
}

public class MonthlyTrendDto
{
    public string Date { get; set; } = default!; // "2024-03-06"
    public long Count { get; set; }
}

/// <summary>Arama sonuçlarında öne çıkan (highlight) kısımları taşıyan DTO.</summary>
public class ElasticSearchResultDto
{
    public ElasticDocumentDto Document { get; set; } = default!;
    public List<string> Highlights { get; set; } = new();
}

/// <summary>ElasticSearch'te saklanan ve aranan belge modeli.</summary>
public class ElasticDocumentDto
{
    public Guid FileId { get; set; }
    public string UniqueId { get; set; } = default!;
    public Guid UserId { get; set; }
    public string FileName { get; set; } = default!;
    public string? Author { get; set; }
    public string? Title { get; set; }
    public string? Subject { get; set; }
    public int PageCount { get; set; }
    public long FileSizeBytes { get; set; }
    public string FileHash { get; set; } = default!;
    public string BlockchainStatus { get; set; } = "pending";
    public string? Content { get; set; }
    public int PageNumber { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime UploadedAt { get; set; }
}

using HR.Metadata.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Infrastructure.Services;

/// <summary>
/// MinIO presigned URL'inden HTTP GET ile PDF dosyasını byte[] olarak indirir.
/// Metadata servisi MinIO'ya doğrudan bağlanmaz — FileUpload servisinin
/// oluşturduğu presigned URL'i kullanır.
/// </summary>
public class MinioDownloadService : IMinioDownloadService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MinioDownloadService> _logger;

    public MinioDownloadService(HttpClient httpClient, ILogger<MinioDownloadService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<byte[]> DownloadAsBytesAsync(string url, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Presigned URL'den dosya indiriliyor: {Url}", url);
        var bytes = await _httpClient.GetByteArrayAsync(url, cancellationToken);
        _logger.LogInformation("{Size:N0} byte indirildi.", bytes.LongLength);
        return bytes;
    }
}

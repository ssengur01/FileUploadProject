using Microsoft.Extensions.Logging;

namespace HR.Messaging.Gmail.API.Services;

public interface IMinioDownloadService
{
    Task<byte[]> DownloadAsBytesAsync(string url, CancellationToken cancellationToken = default);
}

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
        _logger.LogInformation("Gmail: MinIO presigned URL'den dosya indiriliyor: {Url}", url);
        var bytes = await _httpClient.GetByteArrayAsync(url, cancellationToken);
        _logger.LogInformation("Gmail: {Size:N0} byte indirildi.", bytes.LongLength);
        return bytes;
    }
}

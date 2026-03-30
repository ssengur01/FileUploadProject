namespace HR.Metadata.Application.Interfaces;

/// <summary>
/// PDF dosyasını MinIO'dan indirmek için soyutlama.
/// Metadata servisi MinIO'ya doğrudan bağlanır — FileUpload servisini aramaz.
/// </summary>
public interface IMinioDownloadService
{
    /// <summary>Belirtilen bucket/object'i stream olarak indirir.</summary>
    Task<byte[]> DownloadAsBytesAsync(string url, CancellationToken cancellationToken = default);
}

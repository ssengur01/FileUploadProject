namespace HR.FileUpload.Application.Interfaces;

/// <summary>
/// MinIO nesne depolama için soyutlama arayüzü.
/// Stream kullanarak Application katmanının ASP.NET Core'a bağımlı olmasını engeller.
/// Controller IFormFile'ı açıp Stream olarak buraya geçirir.
/// </summary>
public interface IMinioService
{
    /// <summary>Bir dosyayı belirtilen bucket'a yükler ve erişim URL'ini döndürür.</summary>
    Task<string> UploadAsync(Stream fileStream, string contentType, long fileSize, string bucketName, string objectName, CancellationToken cancellationToken = default);

    /// <summary>Belirtilen dosyayı MinIO'dan indirir ve stream döner.</summary>
    Task<Stream> DownloadAsync(string bucketName, string objectName, CancellationToken cancellationToken = default);

    /// <summary>Belirtilen nesneyi MinIO'dan siler.</summary>
    Task DeleteAsync(string bucketName, string objectName, CancellationToken cancellationToken = default);

    /// <summary>Eğer bucket yoksa oluşturur.</summary>
    Task EnsureBucketExistsAsync(string bucketName, CancellationToken cancellationToken = default);
}

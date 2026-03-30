namespace HR.FileUpload.Application.DTOs;


public class FileDocumentDto
{
    public Guid Id { get; set; }
    public string UniqueId { get; set; } = default!;
    public Guid UserId { get; set; }
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long FileSizeBytes { get; set; }
    public string FileSizeFormatted => FormatBytes(FileSizeBytes);
    public string MinioObjectUrl { get; set; } = default!;
    public string BlockchainStatus { get; set; } = default!;
    public DateTime CreatedAt { get; set; }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024):F1} MB";
    }
}

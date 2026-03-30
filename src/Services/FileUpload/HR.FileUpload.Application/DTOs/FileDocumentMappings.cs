using HR.FileUpload.Domain.Entities;

namespace HR.FileUpload.Application.DTOs;


public static class FileDocumentMappings
{
    public static FileDocumentDto ToDto(this FileDocument doc) => new()
    {
        Id = doc.Id,
        UniqueId = doc.UniqueId,
        UserId = doc.UserId,
        FileName = doc.FileName,
        ContentType = doc.ContentType,
        FileSizeBytes = doc.FileSizeBytes,
        MinioObjectUrl = doc.MinioObjectUrl,
        BlockchainStatus = doc.BlockchainStatus,
        CreatedAt = doc.CreatedAt
    };
}

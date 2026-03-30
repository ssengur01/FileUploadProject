using HR.Metadata.Domain.Entities;

namespace HR.Metadata.Application.DTOs;

public static class PdfMetadataMappings
{
    public static PdfMetadataDto ToDto(this PdfMetadata m) => new()
    {
        Id = m.Id,
        FileId = m.FileId,
        UniqueId = m.UniqueId,
        UserId = m.UserId,
        FileName = m.FileName,
        Author = m.Author,
        Title = m.Title,
        Subject = m.Subject,
        PageCount = m.PageCount,
        FileSizeBytes = m.FileSizeBytes,
        FileHash = m.FileHash,
        BlockchainStatus = m.BlockchainStatus,
        BlockchainTxId = m.BlockchainTxId,
        BlockchainConfirmedAt = m.BlockchainConfirmedAt,
        CreatedAt = m.CreatedAt
    };
}

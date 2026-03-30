using System.Collections.Generic;

namespace HR.Metadata.Application.DTOs;

/// <summary>
/// API ve arama response'larında kullanılan metadata DTO'su.
/// </summary>
public class PdfMetadataDto
{
    public Guid Id { get; set; }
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
    public string BlockchainStatus { get; set; } = default!;
    public string? BlockchainTxId { get; set; }
    public DateTime? BlockchainConfirmedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}

/// <summary>Blockchain doğrulama sonucu DTO'su.</summary>
public class VerifyResultDto
{
    public string UniqueId { get; set; } = default!;
    public bool IsVerified { get; set; }
    public string? BlockchainHash { get; set; }
    public string? StoredHash { get; set; }
    public string? TxId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? Message { get; set; }
}

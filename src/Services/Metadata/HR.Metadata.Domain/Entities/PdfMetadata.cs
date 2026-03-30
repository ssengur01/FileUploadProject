using System.Collections.Generic;
using HR.Shared.Core.Entities;

namespace HR.Metadata.Domain.Entities;


public class PdfMetadata : BaseEntity
{
    
    public Guid FileId { get; set; }

   
    public string UniqueId { get; set; } = default!;

   
    public Guid UserId { get; set; }

    
    public string FileName { get; set; } = default!;
    public string? Author { get; set; }
    public string? Title { get; set; }
    public string? Subject { get; set; }
    public string? Creator { get; set; }
    public int PageCount { get; set; }
    public long FileSizeBytes { get; set; }
    public DateTime? PdfCreationDate { get; set; }
    public DateTime? PdfModificationDate { get; set; }

    
    public string FileHash { get; set; } = default!;

   
    public string BlockchainStatus { get; set; } = "pending";
    public string? BlockchainTxId { get; set; }
    public DateTime? BlockchainConfirmedAt { get; set; }

    
    public string MinioObjectUrl { get; set; } = default!;
    public List<string> Tags { get; set; } = new();
    
    // AI Summary cache
    public string? Summary { get; set; }
}

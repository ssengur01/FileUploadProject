using HR.Shared.Core.Entities;

namespace HR.FileUpload.Domain.Entities;


public class FileDocument : BaseEntity
{
    
    public string UniqueId { get; set; } = default!;

    
    public Guid UserId { get; set; }

    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long FileSizeBytes { get; set; }

    public string MinioObjectUrl { get; set; } = default!;

    
    public string MinioBucketName { get; set; } = default!;

    
    public string MinioObjectName { get; set; } = default!;

  
    public string BlockchainStatus { get; set; } = BlockchainStatusValues.Pending;
}

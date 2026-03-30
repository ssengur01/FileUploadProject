using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Contracts.Events;


public class FileUploadedEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public Guid FileId { get; init; }
    public string UniqueId { get; init; } = default!;
    public Guid UserId { get; init; }
    public string FileName { get; init; } = default!;
    public string MinioUrl { get; init; } = default!;
    public string UserEmail { get; init; } = default!;

    protected FileUploadedEvent() { }

    public FileUploadedEvent(Guid fileId, string uniqueId, Guid userId, string fileName, string minioUrl, string userEmail)
    {
        FileId = fileId;
        UniqueId = uniqueId;
        UserId = userId;
        FileName = fileName;
        MinioUrl = minioUrl;
        UserEmail = userEmail;
    }
}

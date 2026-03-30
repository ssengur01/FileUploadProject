using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Contracts.Events;

/// <summary>
/// Metadata servisi işlemi bitirdiğinde (Indexleme + Tagging), Blockchain servisinin 
/// hash kaydı yapması için fırlatılan event.
/// </summary>
public class DocumentProcessedEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public Guid FileId { get; init; }
    public Guid UserId { get; init; }
    public string UniqueId { get; init; } = default!;
    public string FileHash { get; init; } = default!;
    public string FileName { get; init; } = default!;

    protected DocumentProcessedEvent() { }

    public DocumentProcessedEvent(Guid fileId, Guid userId, string uniqueId, string fileHash, string fileName)
    {
        FileId = fileId;
        UserId = userId;
        UniqueId = uniqueId;
        FileHash = fileHash;
        FileName = fileName;
    }
}

using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Contracts.Events;


public class BlockchainConfirmedEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public Guid FileId { get; init; }
    public Guid UserId { get; init; }
    public string UniqueId { get; init; } = default!;
    public string TxId { get; init; } = default!;
    public string Status { get; init; } = default!;
    public DateTime ConfirmedAt { get; init; }
    
    protected BlockchainConfirmedEvent() { }

    public BlockchainConfirmedEvent(Guid fileId, Guid userId, string uniqueId, string txId, string status, DateTime confirmedAt)
    {
        FileId = fileId;
        UserId = userId;
        UniqueId = uniqueId;
        TxId = txId;
        Status = status;
        ConfirmedAt = confirmedAt;
    }
}

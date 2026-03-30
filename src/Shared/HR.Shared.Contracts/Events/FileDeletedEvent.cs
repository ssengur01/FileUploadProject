using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Contracts.Events;

public record FileDeletedEvent(Guid FileId, string UniqueId) : IIntegrationEvent
{
    public Guid EventId => Guid.NewGuid();
    public DateTime CreatedAt => DateTime.UtcNow;
}

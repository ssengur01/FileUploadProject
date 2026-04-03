using HR.Shared.Core.Interfaces;

namespace HR.Shared.Contracts.Events;

public record FileDeletedEvent(Guid FileId, string UniqueId) : IIntegrationEvent
{
    public Guid EventId => Guid.NewGuid();
    public DateTime CreatedAt => DateTime.UtcNow;
}

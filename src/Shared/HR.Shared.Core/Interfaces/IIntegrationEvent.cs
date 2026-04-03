namespace HR.Shared.Core.Interfaces;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime CreatedAt { get; }
}

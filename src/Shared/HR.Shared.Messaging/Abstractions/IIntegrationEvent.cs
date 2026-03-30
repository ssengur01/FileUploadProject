namespace HR.Shared.Messaging.Abstractions;


public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime CreatedAt { get; }
}

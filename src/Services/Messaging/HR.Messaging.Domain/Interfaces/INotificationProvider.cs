using HR.Messaging.Domain.Enums;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.Domain.Interfaces;

public interface INotificationProvider
{
    ProviderType ProviderType { get; }
    NotificationType NotificationType { get; }
    
    Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default);
}

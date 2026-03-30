namespace HR.Notification.Application.Interfaces;

/// <summary>Bildirim göndermek için soyutlama. Gerçek uygulama SignalR HubContext kullanacak.</summary>
public interface INotificationService
{
    /// <summary>Belirli bir kullanıcıya (UserId bazlı gruba) bildirim gönderir.</summary>
    Task SendNotificationToUserAsync(Guid userId, string message, object? data = null);

    /// <summary>Tüm bağlı kullanıcılara bildirim gönderir.</summary>
    Task BroadcastNotificationAsync(string message, object? data = null);
}

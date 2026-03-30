using HR.Notification.API.Hubs;
using HR.Notification.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace HR.Notification.API.Services;

/// <summary>
/// SignalR IHubContext kullanarak bildirim gönderen servis.
/// Notification.API projesindeki Hub'ı kullanır.
/// </summary>
public class SignalRNotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendNotificationToUserAsync(Guid userId, string message, object? data = null)
    {
        // Hub.OnConnectedAsync'de kullanıcıyı UserId adına bir gruba eklemiştik.
        // GroupId'yi tutarlı olması için küçük harfe çevirebiliriz.
        await _hubContext.Clients.Group(userId.ToString().ToLower())
            .SendAsync("ReceiveNotification", new { Message = message, Data = data });
    }

    public async Task BroadcastNotificationAsync(string message, object? data = null)
    {
        await _hubContext.Clients.All
            .SendAsync("ReceiveNotification", new { Message = message, Data = data });
    }
}

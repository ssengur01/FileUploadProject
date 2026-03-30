using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace HR.Notification.API.Hubs;

/// <summary>
/// Real-time bildirimler için SignalR Hub.
/// JWT ile yetkilendirilir. Her kullanıcı kendi UserId'si adına bir gruba otomatik eklenir.
/// </summary>
[Authorize]
public class NotificationHub : Hub
{
    private readonly ILogger<NotificationHub> _logger;

    public NotificationHub(ILogger<NotificationHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier; // JWT'den gelen sub/nameid değeri
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, userId);
            _logger.LogInformation("Kullanıcı {UserId} NotificationHub'a bağlandı. Grup: {GroupId}", userId, userId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            _logger.LogInformation("Kullanıcı {UserId} NotificationHub bağlantısı kesildi.", userId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}

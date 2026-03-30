using HR.Shared.Messaging.Abstractions;

namespace HR.Shared.Contracts.Events;

/// <summary>
/// Çeşitli platformlar üzerinden bildirim göndermek için kullanılan ortak event.
/// </summary>
public record SendNotificationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public string To { get; init; } = default!;
    public string Subject { get; init; } = default!;
    public string Body { get; init; } = default!;
    
    /// <summary>
    /// Bildirim tipi: "Email", "Sms", "WhatsApp" vb.
    /// </summary>
    public string Type { get; init; } = "Email";
    
    /// <summary>
    /// Arka planda hangi sağlayıcının (Gmail, Hotmail, Twilio vb.) 
    /// tercih edileceği (Opsiyonel). Boş bırakılırsa varsayılan kullanılır.
    /// </summary>
    public string? Provider { get; init; }
    
    public DateTime SentAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Ekli dosyalar listesi (FileName ve URL/Path).
    /// </summary>
    public List<MessageAttachment>? Attachments { get; init; }
}

public record MessageAttachment(string FileName, string MediaUrl, string? ContentType = null);

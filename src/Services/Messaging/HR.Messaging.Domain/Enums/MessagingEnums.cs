namespace HR.Messaging.Domain.Enums;

public enum NotificationType
{
    Email,
    Sms,
    Push,
    WhatsApp,
    Telegram
}

public enum ProviderType
{
    Smtp,
    Twilio,
    Netgsm,
    Firebase,
    WhatsAppBusiness,
    TelegramBot
}

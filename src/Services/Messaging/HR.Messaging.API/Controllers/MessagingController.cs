using HR.Shared.Contracts.Events;
using MassTransit;
using Microsoft.AspNetCore.Mvc;

namespace HR.Messaging.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessagingController : ControllerBase
{
    private readonly IPublishEndpoint _publishEndpoint;

    public MessagingController(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    [HttpPost("send-test-email")]
    public async Task<IActionResult> SendTestEmail([FromBody] TestEmailRequest request)
    {
        await _publishEndpoint.Publish(new SendNotificationEvent
        {
            To = request.To,
            Subject = request.Subject,
            Body = request.Body,
            Type = "Email"
        });

        return Ok(new { Message = "Test email event published." });
    }

    [HttpPost("send-test-sms")]
    public async Task<IActionResult> SendTestSms([FromBody] TestSmsRequest request)
    {
        await _publishEndpoint.Publish(new SendNotificationEvent
        {
            To = request.To,
            Subject = "Test SMS",
            Body = request.Message,
            Type = "Sms"
        });

        return Ok(new { Message = "Test SMS event published." });
    }

    [HttpPost("send-test-whatsapp")]
    public async Task<IActionResult> SendTestWhatsApp([FromBody] TestWhatsAppRequest request)
    {
        await _publishEndpoint.Publish(new SendNotificationEvent
        {
            To = request.To,
            Subject = "Test WhatsApp",
            Body = request.Message,
            Type = "WhatsApp"
        });

        return Ok(new { Message = "Test WhatsApp event published." });
    }

    [HttpPost("send-test-telegram")]
    public async Task<IActionResult> SendTestTelegram([FromBody] TestTelegramRequest request)
    {
        await _publishEndpoint.Publish(new SendNotificationEvent
        {
            To = request.To,
            Subject = "Test Telegram",
            Body = request.Message,
            Type = "Telegram"
        });

        return Ok(new { Message = "Test Telegram event published." });
    }
}

public record TestEmailRequest(string To, string Subject, string Body);
public record TestSmsRequest(string To, string Message);
public record TestWhatsAppRequest(string To, string Message);
public record TestTelegramRequest(string To, string Message);

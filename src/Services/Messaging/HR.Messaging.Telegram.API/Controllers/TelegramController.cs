using Microsoft.AspNetCore.Mvc;

namespace HR.Messaging.Telegram.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TelegramController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { Service = "Telegram Messaging API", Status = "Healthy", Timestamp = DateTime.UtcNow });
}

using Microsoft.AspNetCore.Mvc;

namespace HR.Messaging.WhatsApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WhatsAppController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { Service = "WhatsApp Messaging API", Status = "Healthy", Timestamp = DateTime.UtcNow });
}

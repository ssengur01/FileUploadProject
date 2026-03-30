using Microsoft.AspNetCore.Mvc;

namespace HR.Messaging.Sms.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SmsController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { Service = "SMS Messaging API", Status = "Healthy", Timestamp = DateTime.UtcNow });
}

using Microsoft.AspNetCore.Mvc;

namespace HR.Messaging.Gmail.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GmailController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { Service = "Gmail Messaging API", Status = "Healthy", Timestamp = DateTime.UtcNow });
}

using HR.Identity.Application.Features.Auth.Commands.Register;
using HR.Identity.Application.Features.Auth.Queries.Login;
using HR.Shared.Core.Wrappers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HR.Shared.Infrastructure.Services.Monitoring;
using System.Security.Claims;

namespace HR.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator _mediator)
    {
        this._mediator = _mediator;
    }

    [HttpPost("register")]
    public async Task<ActionResult<Result<Guid>>> Register([FromBody] RegisterCommand command)
    {
        return Ok(await _mediator.Send(command));
    }

    [HttpPost("login")]
    public async Task<ActionResult<Result<LoginResponse>>> Login([FromBody] LoginQuery query)
    {
        var result = await _mediator.Send(query);
        if (result.Succeeded)
        {
            SessionMetrics.UserLoggedIn();
        }
        return Ok(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var loginTimeClaim = User.FindFirst("login_time")?.Value;
        if (DateTime.TryParse(loginTimeClaim, out DateTime loginTime))
        {
            SessionMetrics.UserLoggedOut(loginTime);
        }
        return Ok(Result<string>.Success("Başarıyla çıkış yapıldı."));
    }
}

using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using HR.User.Application.Features.Users.Commands.AssignRole;
using HR.User.Application.Features.Users.Commands.UpdateMyProfile;
using HR.User.Application.Features.Users.Queries.GetAllUsers;
using HR.User.Application.Features.Users.Queries.GetMyProfile;
using HR.User.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HR.User.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IMediator mediator, ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    /// <summary>Kimliği doğrulanmış kullanıcının kendi profilini getirir.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<Result<UserProfileDto>>> GetMyProfile()
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized(Result<UserProfileDto>.Failure("Kimlik doğrulama gerekli."));

        var query = new GetMyProfileQuery(_currentUser.UserId.Value);
        return Ok(await _mediator.Send(query));
    }

    /// <summary>Kendi profilini günceller (Department, Position, Phone, Avatar).</summary>
    [HttpPut("me")]
    public async Task<ActionResult<Result<UserProfileDto>>> UpdateMyProfile([FromBody] UpdateMyProfileCommand command)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized(Result<UserProfileDto>.Failure("Kimlik doğrulama gerekli."));

        // Security: IdentityId is always set from JWT, not from request body
        command.IdentityId = _currentUser.UserId.Value;
        return Ok(await _mediator.Send(command));
    }

    /// <summary>Tüm kullanıcıları listeler. Sadece Admin ve HRManager erişebilir.</summary>
    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.HRManager}")]
    public async Task<ActionResult<Result<List<UserProfileDto>>>> GetAllUsers()
    {
        return Ok(await _mediator.Send(new GetAllUsersQuery()));
    }

    /// <summary>Belirtilen kullanıcıya rol atar. Sadece Admin.</summary>
    [HttpPut("{id}/role")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<Result>> AssignRole(Guid id, [FromBody] string role)
    {
        var command = new AssignRoleCommand { UserId = id, Role = role };
        return Ok(await _mediator.Send(command));
    }
}

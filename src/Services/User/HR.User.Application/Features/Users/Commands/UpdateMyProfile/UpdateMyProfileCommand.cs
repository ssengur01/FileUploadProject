using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using MediatR;

namespace HR.User.Application.Features.Users.Commands.UpdateMyProfile;

/// <summary>
/// Kullanıcının kendi profilini güncellemesi için komut.
/// IdentityId JWT'den alınır, request body'den gelmez (güvenlik).
/// </summary>
public class UpdateMyProfileCommand : IRequest<Result<UserProfileDto>>
{
    // Set by controller from JWT — not from request body
    public Guid IdentityId { get; set; }

    // Fields user can update
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AvatarUrl { get; set; }
}

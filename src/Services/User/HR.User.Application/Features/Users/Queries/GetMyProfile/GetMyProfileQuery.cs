using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using MediatR;

namespace HR.User.Application.Features.Users.Queries.GetMyProfile;

/// <summary>
/// JWT'den çıkarılan UserId ile kendi profilini getirir.
/// </summary>
public record GetMyProfileQuery(Guid IdentityId) : IRequest<Result<UserProfileDto>>;

using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using HR.User.Domain.Entities;
using MediatR;

namespace HR.User.Application.Features.Users.Queries.GetMyProfile;

public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, Result<UserProfileDto>>
{
    private readonly IGenericRepository<UserProfile> _userRepository;

    public GetMyProfileQueryHandler(IGenericRepository<UserProfile> userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<UserProfileDto>> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var profiles = await _userRepository.FindAsync(u => u.IdentityId == request.IdentityId, cancellationToken);
        var profile = profiles.FirstOrDefault();

        if (profile is null)
            return Result<UserProfileDto>.Failure("Kullanıcı profili bulunamadı.");

        return Result<UserProfileDto>.Success(profile.ToDto());
    }
}

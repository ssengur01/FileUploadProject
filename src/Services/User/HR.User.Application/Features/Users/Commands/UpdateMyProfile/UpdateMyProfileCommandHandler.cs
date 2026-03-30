using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using HR.User.Domain.Entities;
using MediatR;

namespace HR.User.Application.Features.Users.Commands.UpdateMyProfile;

public class UpdateMyProfileCommandHandler : IRequestHandler<UpdateMyProfileCommand, Result<UserProfileDto>>
{
    private readonly IGenericRepository<UserProfile> _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMyProfileCommandHandler(
        IGenericRepository<UserProfile> userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserProfileDto>> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        var profiles = await _userRepository.FindAsync(u => u.IdentityId == request.IdentityId, cancellationToken);
        var profile = profiles.FirstOrDefault();

        if (profile is null)
            return Result<UserProfileDto>.Failure("Kullanıcı profili bulunamadı.");

        // Only update the fields that were provided (not null)
        if (request.Department is not null) profile.Department = request.Department;
        if (request.Position is not null) profile.Position = request.Position;
        if (request.PhoneNumber is not null) profile.PhoneNumber = request.PhoneNumber;
        if (request.AvatarUrl is not null) profile.AvatarUrl = request.AvatarUrl;

        await _userRepository.UpdateAsync(profile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UserProfileDto>.Success(profile.ToDto(), "Profil başarıyla güncellendi.");
    }
}

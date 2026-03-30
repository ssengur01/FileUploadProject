using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.User.Domain.Entities;
using MediatR;

namespace HR.User.Application.Features.Users.Commands.AssignRole;

public class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand, Result>
{
    private readonly IGenericRepository<UserProfile> _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AssignRoleCommandHandler(
        IGenericRepository<UserProfile> userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignRoleCommand request, CancellationToken cancellationToken)
    {
        // Validate role
        if (!UserRoles.IsValid(request.Role))
            return Result.Failure($"Geçersiz rol: '{request.Role}'. Geçerli roller: {string.Join(", ", UserRoles.All)}");

        var profile = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (profile is null)
            return Result.Failure("Kullanıcı bulunamadı.");

        profile.Role = request.Role;
        await _userRepository.UpdateAsync(profile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success($"Kullanıcıya '{request.Role}' rolü atandı.");
    }
}

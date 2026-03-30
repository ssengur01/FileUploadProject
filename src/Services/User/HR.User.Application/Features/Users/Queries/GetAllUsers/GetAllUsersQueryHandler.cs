using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using HR.User.Domain.Entities;
using MediatR;

namespace HR.User.Application.Features.Users.Queries.GetAllUsers;

public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, Result<List<UserProfileDto>>>
{
    private readonly IGenericRepository<UserProfile> _userRepository;

    public GetAllUsersQueryHandler(IGenericRepository<UserProfile> userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<List<UserProfileDto>>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        var dtos = users.Select(u => u.ToDto()).ToList();
        return Result<List<UserProfileDto>>.Success(dtos);
    }
}

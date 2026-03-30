using HR.Shared.Core.Wrappers;
using HR.User.Application.DTOs;
using MediatR;

namespace HR.User.Application.Features.Users.Queries.GetAllUsers;

/// <summary>
/// Admin yetkisiyle tüm kullanıcı profillerini listeler.
/// </summary>
public record GetAllUsersQuery : IRequest<Result<List<UserProfileDto>>>;

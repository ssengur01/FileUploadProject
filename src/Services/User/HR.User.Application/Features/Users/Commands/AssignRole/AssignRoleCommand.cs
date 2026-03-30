using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.User.Application.Features.Users.Commands.AssignRole;

/// <summary>
/// Admin tarafından kullanıcıya rol atanması için komut.
/// </summary>
public class AssignRoleCommand : IRequest<Result>
{
    public Guid UserId { get; set; }
    public string Role { get; set; } = default!;
}

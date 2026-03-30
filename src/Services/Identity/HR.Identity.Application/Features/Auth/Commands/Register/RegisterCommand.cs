using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Identity.Application.Features.Auth.Commands.Register;

public class RegisterCommand : IRequest<Result<Guid>>
{
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
}

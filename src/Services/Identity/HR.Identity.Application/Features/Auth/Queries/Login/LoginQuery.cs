using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Identity.Application.Features.Auth.Queries.Login;

public class LoginQuery : IRequest<Result<LoginResponse>>
{
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
}

public class LoginResponse
{
    public string AccessToken { get; set; } = default!;
    public int ExpiresIn { get; set; }
}

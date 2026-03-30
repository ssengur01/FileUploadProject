using HR.Identity.Application.Interfaces;
using HR.Identity.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Identity.Application.Features.Auth.Queries.Login;

public class LoginQueryHandler : IRequestHandler<LoginQuery, Result<LoginResponse>>
{
    private readonly IGenericRepository<ApplicationUser> _userRepository;
    private readonly ITokenService _tokenService;

    public LoginQueryHandler(
        IGenericRepository<ApplicationUser> userRepository,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
    }

    public async Task<Result<LoginResponse>> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        // Kullanıcıyı bul
        var users = await _userRepository.FindAsync(u => u.Email == request.Email, cancellationToken);
        var user = users.FirstOrDefault();

        if (user is null)
            return Result<LoginResponse>.Failure("Email veya şifre hatalı.");

        // BCrypt şifre doğrulama
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Result<LoginResponse>.Failure("Email veya şifre hatalı.");

        // JWT üret
        var token = _tokenService.GenerateAccessToken(user);

        return Result<LoginResponse>.Success(new LoginResponse
        {
            AccessToken = token,
            ExpiresIn = 900 // 15 dakika (saniye cinsinden)
        });
    }
}

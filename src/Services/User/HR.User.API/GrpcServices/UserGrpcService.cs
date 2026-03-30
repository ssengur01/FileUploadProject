using Grpc.Core;
using HR.Shared.Contracts.Grpc;
using HR.Shared.Core.Interfaces;
using HR.User.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace HR.User.API.GrpcServices;

/// <summary>
/// User servisinin gRPC sunucusu (Implementation).
/// </summary>
public class UserGrpcServer : HR.Shared.Contracts.Grpc.UserGrpcService.UserGrpcServiceBase
{
    private readonly IGenericRepository<UserProfile> _userRepository;
    private readonly ILogger<UserGrpcServer> _logger;

    public UserGrpcServer(
        IGenericRepository<UserProfile> userRepository,
        ILogger<UserGrpcServer> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    /// <summary>
    /// Kullanıcı ID'si ile profil bilgisini getirir (Unary).
    /// </summary>
    public override async Task<GetUserProfileResponse> GetUserProfile(
        GetUserProfileRequest request,
        ServerCallContext context)
    {
        _logger.LogInformation(
            "[gRPC] GetUserProfile çağrıldı. UserId: {UserId}", request.UserId);

        if (!Guid.TryParse(request.UserId, out var userId))
        {
            _logger.LogWarning("[gRPC] Geçersiz UserId formatı: {UserId}", request.UserId);
            return new GetUserProfileResponse { Found = false };
        }

        var profiles = await _userRepository.FindAsync(
            u => u.IdentityId == userId,
            context.CancellationToken);

        var profile = profiles.FirstOrDefault();

        if (profile is null)
        {
            _logger.LogWarning("[gRPC] Kullanıcı profili bulunamadı. UserId: {UserId}", userId);
            return new GetUserProfileResponse { Found = false };
        }

        _logger.LogInformation(
            "[gRPC] Kullanıcı profili döndürüldü. Email: {Email}, Role: {Role}",
            profile.Email, profile.Role);

        return new GetUserProfileResponse
        {
            UserId = profile.IdentityId.ToString(),
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Role = profile.Role,
            Found = true
        };
    }
}

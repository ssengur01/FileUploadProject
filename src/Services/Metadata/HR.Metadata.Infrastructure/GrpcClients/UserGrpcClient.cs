using HR.Metadata.Application.Interfaces;
using HR.Shared.Contracts.Grpc;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Infrastructure.GrpcClients;

/// <summary>
/// User servisine gRPC Unary çağrısı yapan istemci implementasyonu (Metadata servisi için).
/// </summary>
public class UserGrpcClient : IUserGrpcClient
{
    private readonly UserGrpcService.UserGrpcServiceClient _client;
    private readonly ILogger<UserGrpcClient> _logger;

    public UserGrpcClient(
        UserGrpcService.UserGrpcServiceClient client,
        ILogger<UserGrpcClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<UserProfileGrpcResult> GetUserProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[gRPC Client] Metadata → User: GetUserProfile isteği. UserId: {UserId}", userId);

        try
        {
            var response = await _client.GetUserProfileAsync(
                new GetUserProfileRequest { UserId = userId.ToString() },
                cancellationToken: cancellationToken);

            if (!response.Found)
            {
                _logger.LogWarning(
                    "[gRPC Client] Kullanıcı bulunamadı. UserId: {UserId}", userId);
                return new UserProfileGrpcResult(false, userId.ToString(), "", "", "", "");
            }

            _logger.LogInformation(
                "[gRPC Client] Kullanıcı profili alındı. Email: {Email}", response.Email);

            return new UserProfileGrpcResult(
                true,
                response.UserId,
                response.Email,
                response.FirstName,
                response.LastName,
                response.Role);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "[gRPC Client] GetUserProfile hatası. UserId: {UserId}", userId);
            return new UserProfileGrpcResult(false, userId.ToString(), "", "", "", "");
        }
    }
}

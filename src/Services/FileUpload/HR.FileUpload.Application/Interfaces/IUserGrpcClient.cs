namespace HR.FileUpload.Application.Interfaces;

/// <summary>
/// User mikroservisine gRPC üzerinden bağlanarak kullanıcı profil bilgisini çeker.
/// </summary>
public interface IUserGrpcClient
{
    /// <summary>
    /// UserId ile kullanıcı e-postasını ve profil bilgisini döner.
    /// </summary>
    Task<UserProfileGrpcResult> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// gRPC çağrısının sonucunu taşıyan DTO.
/// </summary>
public record UserProfileGrpcResult(
    bool Found,
    string UserId,
    string Email,
    string FirstName,
    string LastName,
    string Role);

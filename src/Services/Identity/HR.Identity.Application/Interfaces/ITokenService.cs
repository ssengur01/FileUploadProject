using HR.Identity.Domain.Entities;

namespace HR.Identity.Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(ApplicationUser user);
}

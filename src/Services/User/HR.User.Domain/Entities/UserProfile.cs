using HR.Shared.Core.Entities;

namespace HR.User.Domain.Entities;

/// <summary>
/// Kullanıcının profil bilgilerini tutar.
/// Identity servisindeki kimlik doğrulama bilgisinden ayrı tutulur.
/// UserRegisteredEvent consume edildikten sonra bu kayıt oluşturulur.
/// </summary>
public class UserProfile : BaseEntity
{
    /// <summary>
    /// Identity servisindeki ApplicationUser.Id ile eşleşir.
    /// Ayrı veritabanında olduğu için FK değil, Guid olarak tutulur.
    /// </summary>
    public Guid IdentityId { get; set; }
    
    public string Email { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string FullName => $"{FirstName} {LastName}";
    
    public string Role { get; set; } = UserRoles.Employee;
    
    // Profil ek bilgileri
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

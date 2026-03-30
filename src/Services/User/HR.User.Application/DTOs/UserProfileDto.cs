namespace HR.User.Application.DTOs;

/// <summary>
/// API Response'larında kullanılacak kullanıcı profil DTO'su.
/// İç entity yapısını dışarıya sızdırmaz.
/// </summary>
public class UserProfileDto
{
    public Guid Id { get; set; }
    public Guid IdentityId { get; set; }
    public string Email { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public string Role { get; set; } = default!;
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? PhoneNumber { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

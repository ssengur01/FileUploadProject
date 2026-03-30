using HR.User.Domain.Entities;

namespace HR.User.Application.DTOs;


public static class UserProfileMappings
{
    public static UserProfileDto ToDto(this UserProfile profile) => new()
    {
        Id = profile.Id,
        IdentityId = profile.IdentityId,
        Email = profile.Email,
        FirstName = profile.FirstName,
        LastName = profile.LastName,
        FullName = profile.FullName,
        Role = profile.Role,
        Department = profile.Department,
        Position = profile.Position,
        PhoneNumber = profile.PhoneNumber,
        AvatarUrl = profile.AvatarUrl,
        IsActive = profile.IsActive,
        CreatedAt = profile.CreatedAt
    };
}

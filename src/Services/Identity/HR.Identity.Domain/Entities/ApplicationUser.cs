using HR.Shared.Core.Entities;

namespace HR.Identity.Domain.Entities;


public class ApplicationUser : BaseEntity
{
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    
   
    public string Role { get; set; } = "Employee"; 
}

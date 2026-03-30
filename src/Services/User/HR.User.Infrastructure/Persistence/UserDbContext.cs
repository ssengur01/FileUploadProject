using HR.User.Domain.Entities;
using HR.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HR.User.Infrastructure.Persistence;


public class UserDbContext : BaseDbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.LastName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Role).IsRequired().HasMaxLength(50).HasDefaultValue(UserRoles.Employee);
            entity.Property(u => u.Department).HasMaxLength(100);
            entity.Property(u => u.Position).HasMaxLength(100);
            entity.Property(u => u.PhoneNumber).HasMaxLength(20);
            entity.Property(u => u.AvatarUrl).HasMaxLength(500);

            entity.HasIndex(u => u.IdentityId).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();

            
            entity.Ignore(u => u.FullName);
        });
    }
}

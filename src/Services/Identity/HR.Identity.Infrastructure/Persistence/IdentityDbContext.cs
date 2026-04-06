using HR.Identity.Domain.Entities;
using HR.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HR.Identity.Infrastructure.Persistence;

/// <summary>
/// Identity servisine ait veritabanı context'i.
/// BaseDbContext'ten türeyerek otomatik filter ve mapping kazanır.
/// </summary>
public class IdentityDbContext : BaseDbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options)
    {
    }

    public DbSet<ApplicationUser> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Konfigürasyonlar
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Email).IsRequired().HasMaxLength(100);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(255);
            entity.Property(u => u.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(u => u.LastName).IsRequired().HasMaxLength(50);
        });

        // Seed Admin User
        modelBuilder.Entity<ApplicationUser>().HasData(new ApplicationUser
        {
            Id = Guid.Parse("d6e8b4e7-8f5a-4b9d-bcbc-7a2e8c1d5e3f"),
            Email = "sengursevval03@gmail.com",
            FirstName = "Sevval",
            LastName = "Sengur",
            Role = "Admin",
            PasswordHash = "AQAAAAEAACcQAAAAEFA8D9G0H1J2K3L4M5N6O7P8Q9R0S1T2U3V4W5X6Y7Z8" // Placeholder hash
        });
    }
}

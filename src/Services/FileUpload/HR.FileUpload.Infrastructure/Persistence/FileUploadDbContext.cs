using HR.FileUpload.Domain.Entities;
using HR.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HR.FileUpload.Infrastructure.Persistence;

/// <summary>
/// File Upload servisine ait veritabanı context'i.
/// </summary>
public class FileUploadDbContext : BaseDbContext
{
    public FileUploadDbContext(DbContextOptions<FileUploadDbContext> options) : base(options)
    {
    }

    public DbSet<FileDocument> FileDocuments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<FileDocument>(entity =>
        {
            entity.Property(f => f.UniqueId).IsRequired().HasMaxLength(24);
            entity.Property(f => f.FileName).IsRequired().HasMaxLength(255);
            entity.Property(f => f.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(f => f.MinioObjectUrl).IsRequired().HasMaxLength(2000);
            entity.Property(f => f.MinioBucketName).IsRequired().HasMaxLength(100);
            entity.Property(f => f.MinioObjectName).IsRequired().HasMaxLength(100);
            entity.Property(f => f.BlockchainStatus)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(BlockchainStatusValues.Pending);

            entity.HasIndex(f => f.UniqueId).IsUnique();
            entity.HasIndex(f => f.UserId);
        });
    }
}

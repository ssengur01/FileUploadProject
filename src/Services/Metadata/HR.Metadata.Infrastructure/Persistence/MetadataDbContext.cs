using HR.Metadata.Domain.Entities;
using HR.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HR.Metadata.Infrastructure.Persistence;

public class MetadataDbContext : BaseDbContext
{
    public MetadataDbContext(DbContextOptions<MetadataDbContext> options) : base(options) { }

    public DbSet<PdfMetadata> PdfMetadataRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PdfMetadata>(entity =>
        {
            entity.Property(m => m.UniqueId).IsRequired().HasMaxLength(24);
            entity.Property(m => m.FileName).IsRequired().HasMaxLength(255);
            entity.Property(m => m.FileHash).IsRequired().HasMaxLength(64);
            entity.Property(m => m.BlockchainStatus).IsRequired().HasMaxLength(20).HasDefaultValue("pending");
            entity.Property(m => m.BlockchainTxId).HasMaxLength(255);
            entity.Property(m => m.Author).HasMaxLength(255);
            entity.Property(m => m.Title).HasMaxLength(500);
            entity.Property(m => m.Subject).HasMaxLength(500);
            entity.Property(m => m.Creator).HasMaxLength(255);
            entity.Property(m => m.MinioObjectUrl).IsRequired().HasMaxLength(2000);
            entity.Property(m => m.Tags);

            entity.HasIndex(m => m.FileId).IsUnique();
            entity.HasIndex(m => m.UniqueId).IsUnique();
            entity.HasIndex(m => m.UserId);
            entity.HasIndex(m => m.BlockchainStatus);
        });
    }
}

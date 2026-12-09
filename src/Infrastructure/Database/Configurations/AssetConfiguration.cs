using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class AssetConfiguration : IEntityTypeConfiguration<Asset>
    {
        public void Configure(EntityTypeBuilder<Asset> b)
        {
            b.ToTable("Assets");
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();

            b.Property(a => a.Kind).HasConversion<string>().HasMaxLength(16).IsRequired();

            b.Property(a => a.OriginalName).HasMaxLength(255).IsRequired();

            // Must be unique, or two assets could overwrite each other's file.
            b.Property(a => a.StoredName).HasMaxLength(128).IsRequired();
            b.HasIndex(a => a.StoredName).IsUnique();

            b.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
            b.Property(a => a.SizeBytes).IsRequired();
            b.Property(a => a.UploadedAt).IsRequired();

            b.HasIndex(a => a.Kind);
        }
    }
}
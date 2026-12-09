using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class PublishedVersionConfiguration : IEntityTypeConfiguration<PublishedVersion>
    {
        public void Configure(EntityTypeBuilder<PublishedVersion> b)
        {
            b.ToTable("PublishedVersions");
            b.HasKey(v => v.Id);
            b.Property(v => v.Id).ValueGeneratedNever();
            b.Property(v => v.VersionNumber).IsRequired();
            b.Property(v => v.PublishedAt).IsRequired();

            b.Property(v => v.Snapshot).HasConversion(JsonConversions.SnapshotConverter).IsRequired();

            // The answer key is stored beside the snapshot (see PublishedVersion.CorrectAnswers).
            b.Property(v => v.CorrectAnswers).HasConversion(JsonConversions.CorrectAnswersConverter).IsRequired();

            b.HasOne<Project>().WithMany().HasForeignKey(v => v.ProjectId).OnDelete(DeleteBehavior.Cascade);

            // Two concurrent publishes can't get the same version number: the second insert fails.
            b.HasIndex(v => new { v.ProjectId, v.VersionNumber }).IsUnique();
        }
    }
}
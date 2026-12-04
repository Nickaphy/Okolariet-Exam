using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> b)
        {
            b.ToTable("Projects");
            // Concurrency token: the UPDATE/DELETE only matches if nobody changed the row since it was loaded.
            b.Property<byte[]>("RowVersion").IsRowVersion();
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
            b.Property(p => p.Appearance).HasConversion(JsonConversions.AppearanceConverter).IsRequired();

            // The kiosk's start page. NoAction: pages already cascade from Project, and a second cascade would be a cycle SQL Server rejects.
            // "The start page can't be deleted" is enforced in the use case (IIsMainModdedTemplateAsync).
            b.HasOne<ModdedTemplate>().WithMany()
                .HasForeignKey(p => p.MainModdedTemplateId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
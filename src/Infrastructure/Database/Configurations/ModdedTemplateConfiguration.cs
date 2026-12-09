using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class ModdedTemplateConfiguration : IEntityTypeConfiguration<ModdedTemplate>
    {
        public void Configure(EntityTypeBuilder<ModdedTemplate> b)
        {
            b.ToTable("ModdedTemplates");
            // Concurrency token: the UPDATE/DELETE only matches if nobody changed the row since it was loaded.
            b.Property<byte[]>("RowVersion").IsRowVersion();
            b.HasKey(m => m.Id);
            b.Property(m => m.Id).ValueGeneratedNever();

            // No foreign key: templates are defined in code.
            b.Property(m => m.TemplateType).HasMaxLength(64).IsRequired();
            b.Property(m => m.Title).HasMaxLength(120).IsRequired();
            b.Property(m => m.Appearance).HasConversion(JsonConversions.AppearanceConverter).IsRequired();
            b.Property(m => m.IdleSeconds).IsRequired();

            b.HasOne<Project>().WithMany().HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(m => new { m.ProjectId, m.SortOrder });

            // Items live in a private field, so EF uses the field. AutoInclude, because SetItem must see existing items to decide create vs replace.
            b.HasMany(m => m.Items).WithOne().HasForeignKey(i => i.ModdedTemplateId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(m => m.Items).HasField("items").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        }
    }
}
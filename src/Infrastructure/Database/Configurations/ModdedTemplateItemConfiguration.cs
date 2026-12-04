using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class ModdedTemplateItemConfiguration : IEntityTypeConfiguration<ModdedTemplateItem>
    {
        public void Configure(EntityTypeBuilder<ModdedTemplateItem> b)
        {
            b.ToTable("ModdedTemplateItems");
            b.Property<byte[]>("RowVersion").IsRowVersion();   // Forces E/F Core to use the versions, similar to ETag
            b.HasKey(i => i.Id);
            b.Property(i => i.Id).ValueGeneratedNever();
            b.Property(i => i.SlotKey).HasMaxLength(64).IsRequired();
            b.Property(i => i.Text).HasMaxLength(500);

            // At most one item per slot per page; this makes SetItem an upsert.
            b.HasIndex(i => new { i.ModdedTemplateId, i.SlotKey }).IsUnique();

            // The relation to the owning ModdedTemplate is configured in ModdedTemplateConfiguration.
            // NoAction on the two relations below avoids multiple cascade paths; deleting a referenced asset or page is
            // prevented in the use cases (IAssetInUseAsync, IIsLinkedFromButtonAsync).
            b.HasOne<Asset>().WithMany().HasForeignKey(i => i.AssetId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne<ModdedTemplate>().WithMany().HasForeignKey(i => i.TargetModdedTemplateId).OnDelete(DeleteBehavior.NoAction);
        }
    }
}
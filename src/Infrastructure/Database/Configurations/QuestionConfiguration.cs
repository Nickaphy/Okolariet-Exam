using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
    {
        public void Configure(EntityTypeBuilder<Question> b)
        {
            b.ToTable("Questions");
            // Concurrency token: the UPDATE/DELETE only matches if nobody changed the row since it was loaded.
            b.Property<byte[]>("RowVersion").IsRowVersion();
            b.HasKey(q => q.Id);
            b.Property(q => q.Id).ValueGeneratedNever();
            b.Property(q => q.Text).HasMaxLength(500).IsRequired();
            b.Property(q => q.SortOrder).IsRequired();

            b.Property(q => q.IsActive).IsRequired();

            b.HasOne<ModdedTemplate>().WithMany().HasForeignKey(q => q.ModdedTemplateId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Asset>().WithMany().HasForeignKey(q => q.AssetId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(q => new { q.ModdedTemplateId, q.SortOrder });

            // Answers live in a private field. AutoInclude, because rules like HasExactlyOneCorrectAnswer need all answers.
            b.HasMany(q => q.Answers).WithOne().HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(q => q.Answers).HasField("answers").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        }
    }
}
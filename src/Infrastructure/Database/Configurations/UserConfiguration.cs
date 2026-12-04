using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> b)
        {
            b.ToTable("Users");
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).ValueGeneratedNever();

            b.Property(u => u.NickName).HasMaxLength(64).IsRequired();
            b.Property(u => u.CreatedAt).IsRequired();

            // Score is stored as two columns on Users; Percentage is calculated, not stored.
            b.OwnsOne(u => u.Score, s =>
            {
                s.Property(x => x.Correct).HasColumnName("Correct").IsRequired();
                s.Property(x => x.TotalQuestions).HasColumnName("TotalQuestions").IsRequired();
                s.Ignore(x => x.Percentage);
            });
            b.Navigation(u => u.Score).IsRequired();

            b.HasOne<Session>().WithMany().HasForeignKey(u => u.SessionId).OnDelete(DeleteBehavior.Cascade);

            // NoAction: Users is already reached through Session; a second cascade would create multiple paths.
            b.HasOne<ModdedTemplate>().WithMany().HasForeignKey(u => u.ModdedTemplateId).OnDelete(DeleteBehavior.NoAction);

            b.HasIndex(u => new { u.ModdedTemplateId, u.CreatedAt });

            // One saved score per session and quiz (the API's rule, otherwise 409), enforced by the database so it holds under concurrent requests.
            b.HasIndex(u => new { u.SessionId, u.ModdedTemplateId }).IsUnique();
        }
    }
}
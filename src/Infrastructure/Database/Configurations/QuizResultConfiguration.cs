using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class QuizResultConfiguration : IEntityTypeConfiguration<QuizResult>
    {
        public void Configure(EntityTypeBuilder<QuizResult> b)
        {
            b.ToTable("QuizResults");
            b.HasKey(r => r.Id);
            b.Property(r => r.Id).ValueGeneratedNever();

            // All four properties are get-only in the domain, so they are mapped explicitly.
            b.Property(r => r.SessionId).IsRequired();
            b.Property(r => r.QuestionId).IsRequired();
            b.Property(r => r.AnswerId).IsRequired();
            b.Property(r => r.IsCorrect).IsRequired();

            // Results are deleted with their session, so "reset results for a project" is one delete of its sessions.
            b.HasOne<Session>().WithMany().HasForeignKey(r => r.SessionId).OnDelete(DeleteBehavior.Cascade);

            // NoAction: questions and answers already reach this table through the project's cascade path.
            b.HasOne<Question>().WithMany().HasForeignKey(r => r.QuestionId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne<Answer>().WithMany().HasForeignKey(r => r.AnswerId).OnDelete(DeleteBehavior.NoAction);

            // A question can be answered once per session, enforced even under concurrent requests (hence ITryAddQuizResultAsync).
            b.HasIndex(r => new { r.SessionId, r.QuestionId }).IsUnique();

            b.HasIndex(r => r.QuestionId);
        }
    }
}
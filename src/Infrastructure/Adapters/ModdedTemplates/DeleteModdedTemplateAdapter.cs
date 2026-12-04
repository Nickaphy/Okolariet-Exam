using Application.OutBoundPort.IModdedTemplateRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.ModdedTemplates
{
    public sealed class DeleteModdedTemplateAdapter(OkolarietDbContext db) : IDeleteModdedTemplateAsync
    {
        // Items, questions and answers go with the page (cascade). For a played quiz, highscores (Users) and answers (QuizResults)
        // are deleted first: their foreign keys are NoAction, so the database would refuse. The editor warns before staff remove
        // a quiz or change its template. One transaction.
        public async Task DeleteModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var questionIds = db.Questions
                .Where(q => q.ModdedTemplateId == moddedTemplate.Id)
                .Select(q => q.Id);

            await db.QuizResults.Where(r => questionIds.Contains(r.QuestionId)).ExecuteDeleteAsync(ct);
            await db.Users.Where(u => u.ModdedTemplateId == moddedTemplate.Id).ExecuteDeleteAsync(ct);

            db.ModdedTemplates.Remove(moddedTemplate);
            await db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
        }
    }
}

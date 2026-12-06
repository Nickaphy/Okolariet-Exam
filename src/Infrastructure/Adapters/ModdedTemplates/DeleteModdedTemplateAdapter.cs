using Application.OutBoundPort.IModdedTemplateRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.ModdedTemplates
{
    public sealed class DeleteModdedTemplateAdapter(OkolarietDbContext db) : IDeleteModdedTemplateAsync
    {
        // Deletes the page. Items, questions and answers go with it (cascade in the database).
        //
        // For a quiz that guests have played, its highscores (Users) and the guests' answers (QuizResults) are
        // deleted first: their foreign keys to the page and its questions are NoAction (see UserConfiguration and
        // QuizResultConfiguration), so the database would otherwise refuse to delete the page.
        // The editor warns about this before staff remove a quiz or change its template.
        // Everything happens in one transaction: either all of it is deleted, or nothing.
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

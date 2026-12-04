using Application.OutBoundPort.IQuestionRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Questions
{
    public sealed class UpdateQuestionAdapter(OkolarietDbContext db) : IUpdateQuestionAsync
    {
        // No db.Update(): same reason as UpdateModdedTemplateAdapter.
        // The question row is always written (even if only an answer changed), so its RowVersion changes and two
        // simultaneous saves of the same question cannot both succeed.
        public Task UpdateQuestionAsync(Question question, CancellationToken ct)
        {
            db.Entry(question).Property(q => q.Text).IsModified = true;
            return db.SaveChangesAsync(ct);
        }
    }
}
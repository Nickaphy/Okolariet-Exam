using Application.OutBoundPort.IQuestionRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Questions
{
    public sealed class UpdateQuestionAdapter(OkolarietDbContext db) : IUpdateQuestionAsync
    {
        // No db.Update(): same reason as UpdateModdedTemplateAdapter.
        public Task UpdateQuestionAsync(Question question, CancellationToken ct) =>
            db.SaveChangesAsync(ct);
    }
}
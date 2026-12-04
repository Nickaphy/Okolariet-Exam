using Application.OutBoundPort.IQuestionRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Questions
{
    public sealed class AddQuestionAdapter(OkolarietDbContext db) : IAddQuestionAsync
    {
        public async Task AddQuestionAsync(Question question, CancellationToken ct)
        {
            db.Questions.Add(question);
            await db.SaveChangesAsync(ct);
        }
    }
}
using Application.OutBoundPort.IQuestionRepository;
using Domain.Entities;
using Domain.Exceptions;

namespace xUnitTests.ApplicationTests.Fakes
{
    public class FakeQuestionRepository :
        IAddQuestionAsync, IGetQuestionByIdAsync, IListQuestionsByTemplateAsync, IUpdateQuestionAsync
    {
        public List<Question> Questions { get; } = new();
        public int UpdateCount { get; private set; }   // lets a test check that the use case actually saved
        public bool ConflictOnSave { get; set; }   // simulates someone else saving first (ConcurrencyException)

        public Task AddQuestionAsync(Question question, CancellationToken ct)
        {
            Questions.Add(question);
            return Task.CompletedTask;
        }

        public Task<Question?> GetQuestionByIdAsync(Guid questionId, CancellationToken ct)
            => Task.FromResult(Questions.FirstOrDefault(q => q.Id == questionId));

        public Task<IReadOnlyList<Question>> ListQuestionsByTemplateAsync(Guid moddedTemplateId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<Question>>(Questions.Where(q => q.ModdedTemplateId == moddedTemplateId).ToList());

        public Task UpdateQuestionAsync(Question question, CancellationToken ct)
        {
            if (ConflictOnSave) throw new ConcurrencyException("Changed by someone else.");
            UpdateCount++;
            return Task.CompletedTask;
        }
    }
}

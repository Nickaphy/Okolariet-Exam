using Domain.Entities;

namespace Application.OutBoundPort.QuestionRepository
{
    public interface IAddQuestionAsync
    {
        Task AddQuestionAsync(Question question, CancellationToken ct);
    }
}

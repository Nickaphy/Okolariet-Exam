using Domain.Entities;

namespace Application.OutBoundPort.QuestionRepository
{
    public interface IUpdateQuestionAsync
    {
        Task UpdateQuestionAsync(Question question, CancellationToken ct);
    }
}

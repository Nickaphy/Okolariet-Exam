using Domain.Entities;

namespace Application.OutBoundPort.QuestionRepository
{
    public interface IGetQuestionByIdAsync
    {
        Task<Question?> GetQuestionByIdAsync(Guid questionId, CancellationToken ct);
    }
}

using Domain.Entities;

namespace Application.OutBoundPort.QuizResultRepository
{
    public interface IListQuizResultsBySessionAsync
    {
        Task<IReadOnlyList<QuizResult>> ListBySessionAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}
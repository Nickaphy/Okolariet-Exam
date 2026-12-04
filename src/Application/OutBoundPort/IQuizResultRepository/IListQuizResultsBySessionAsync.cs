using Domain.Entities;

namespace Application.OutBoundPort.IQuizResultRepository
{
    public interface IListQuizResultsBySessionAsync
    {
        Task<IReadOnlyList<QuizResult>> ListBySessionAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}
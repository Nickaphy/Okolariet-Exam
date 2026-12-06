using Domain.Entities;

namespace Application.OutBoundPort.IQuizResultRepository
{
    public interface IListQuizResultsBySessionAsync
    {
        // Outbound, returning the sessions recorded answers
        Task<IReadOnlyList<QuizResult>> ListBySessionAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}
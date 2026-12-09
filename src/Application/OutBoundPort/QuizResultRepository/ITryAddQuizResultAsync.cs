using System.Net.Quic;
using System.Reflection.Metadata;
using Domain.Entities;

namespace Application.OutBoundPort.QuizResultRepository
{
    public interface ITryAddQuizResultAsync
    {
        // Returns false if this session already answered this question.
        Task<bool> TryAddAsync(
            QuizResult quizResult,
            CancellationToken ct
        );
    }
}
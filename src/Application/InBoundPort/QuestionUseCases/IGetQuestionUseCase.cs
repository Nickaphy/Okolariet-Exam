using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.QuestionUseCases
{
    public interface IGetQuestionUseCase
    {
        Task<Result<Question>> GetAsync(Guid id, CancellationToken ct);
    }
}
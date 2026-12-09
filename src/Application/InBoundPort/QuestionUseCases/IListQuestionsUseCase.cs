using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.QuestionUseCases
{
    public interface IListQuestionsUseCase
    {
        Task<Result<IReadOnlyList<Question>>> ListAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}
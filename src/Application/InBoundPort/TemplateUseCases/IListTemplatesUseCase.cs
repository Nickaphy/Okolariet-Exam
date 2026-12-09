using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.TemplateUseCases
{
    public interface IListTemplatesUseCase
    {
        Task<Result<IReadOnlyList<Template>>> ListAsync(CancellationToken ct);
    }
}
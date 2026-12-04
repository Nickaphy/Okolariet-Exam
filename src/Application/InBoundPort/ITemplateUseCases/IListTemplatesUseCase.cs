using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.ITemplateUseCases
{
    public interface IListTemplatesUseCase
    {
        Task<Result<IReadOnlyList<Template>>> ListAsync(CancellationToken ct);
    }
}
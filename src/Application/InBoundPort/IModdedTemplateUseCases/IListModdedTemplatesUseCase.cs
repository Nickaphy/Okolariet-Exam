using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface IListModdedTemplatesUseCase
    {
        Task<Result<IReadOnlyList<ModdedTemplate>>> ListAsync(Guid projectId, CancellationToken ct);
    }
}
using Domain.Entities;

namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IListModdedTemplatesByProjectAsync
    {
        Task<IReadOnlyList<ModdedTemplate>> ListModdedTemplatesByProjectAsync(Guid projectId, CancellationToken ct);
    }
}
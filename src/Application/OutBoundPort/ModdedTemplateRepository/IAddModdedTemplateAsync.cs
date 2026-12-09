using Domain.Entities;

namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IAddModdedTemplateAsync
    {
        Task AddModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct);
    }
}
using Domain.Entities;

namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IDeleteModdedTemplateAsync
    {
        Task DeleteModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct);
    }
}
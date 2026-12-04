using Domain.Entities;

namespace Application.OutBoundPort.IModdedTemplateRepository
{
    public interface IDeleteModdedTemplateAsync
    {
        Task DeleteModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct);
    }
}
using Domain.Entities;

namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IUpdateModdedTemplateAsync
    {
        Task UpdateModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct);   
        // also saves new/changed/removed items
    }
}
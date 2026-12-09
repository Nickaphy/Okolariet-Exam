using Domain.Entities;

namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IGetModdedTemplateByIdAsync
    {
        Task<ModdedTemplate?> GetModdedTemplateByIdAsync(Guid moddedTemplateId, CancellationToken ct);   
        // includes its Items
    }
}
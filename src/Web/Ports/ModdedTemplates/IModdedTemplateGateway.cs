using Web.Api.Contracts;
using Web.Ports.Helpers;

namespace Web.Ports.ModdedTemplates
{
    public interface IModdedTemplateGateway
    {
        Task<IReadOnlyList<ModdedTemplateSummary>> ListModdedTemplates(Guid projectId, CancellationToken cancellationToken = default);
        Task<ModdedTemplate> CreateModdedTemplate(Guid projectId, ModdedTemplateCreate body, CancellationToken cancellationToken = default);
        Task<ModdedTemplate> GetModdedTemplate(Guid moddedTemplateId, CancellationToken cancellationToken = default);

        // Also returns the page's ETag, needed as If-Match by UpdateModdedTemplate.
        Task<Versioned<ModdedTemplate>> GetModdedTemplateWithETag(Guid moddedTemplateId, CancellationToken cancellationToken = default);
        Task<ModdedTemplate> UpdateModdedTemplate(Guid moddedTemplateId, ModdedTemplateUpdate body, string ifMatch, CancellationToken cancellationToken = default);
        Task DeleteModdedTemplate(Guid moddedTemplateId, CancellationToken cancellationToken = default);
    }
}
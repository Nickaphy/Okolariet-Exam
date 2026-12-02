using Web.Api;                     // IModdedTemplatesApi
using Web.Api.Contracts;           // ModdedTemplate, ModdedTemplateSummary, ...
using Web.Helpers;                 // .Unwrap(), .EnsureSuccess()
using Web.Ports.Helpers;           // Versioned
using Web.Ports.ModdedTemplates;   // IModdedTemplateGateway

namespace Web.Adapters.ModdedTemplates
{
    public class ModdedTemplateGateway(IModdedTemplatesApi api) : IModdedTemplateGateway
    {
        public async Task<IReadOnlyList<ModdedTemplateSummary>> ListModdedTemplates(Guid projectId, CancellationToken cancellationToken = default)
            => (await api.ListModdedTemplates(projectId, cancellationToken)).Unwrap().ToList();

        public async Task<ModdedTemplate> CreateModdedTemplate(Guid projectId, ModdedTemplateCreate body, CancellationToken cancellationToken = default)
            => (await api.CreateModdedTemplate(projectId, body, cancellationToken)).Unwrap();

        public async Task<ModdedTemplate> GetModdedTemplate(Guid moddedTemplateId, CancellationToken cancellationToken = default)
            => (await api.GetModdedTemplate(moddedTemplateId, cancellationToken)).Unwrap();

        // The ETag is in the response's headers, not in the page itself, so it is read out here.
        public async Task<Versioned<ModdedTemplate>> GetModdedTemplateWithETag(Guid moddedTemplateId, CancellationToken cancellationToken = default)
        {
            var response = await api.GetModdedTemplate(moddedTemplateId, cancellationToken);
            return new Versioned<ModdedTemplate>(response.Unwrap(), response.Headers?.ETag?.Tag);
        }

        public async Task<ModdedTemplate> UpdateModdedTemplate(Guid moddedTemplateId, ModdedTemplateUpdate body, string ifMatch, CancellationToken cancellationToken = default)
            => (await api.UpdateModdedTemplate(moddedTemplateId, body, ifMatch, cancellationToken)).Unwrap();

        public async Task DeleteModdedTemplate(Guid moddedTemplateId, CancellationToken cancellationToken = default)
            => (await api.DeleteModdedTemplate(moddedTemplateId, cancellationToken)).EnsureSuccess();
    }
}
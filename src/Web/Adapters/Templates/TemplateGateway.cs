using Web.Api;
using Web.Api.Contracts;
using Web.Helpers;
using Web.Ports.Templates;

namespace Web.Adapters.Templates
{
    // No delete here: staff must not delete a template (only modded ones).
    public class TemplateGateway(ITemplatesApi api) : ITemplateGateway
    {
        public async Task<IReadOnlyList<Template>> ListTemplates(CancellationToken cancellationToken = default)
            => (await api.ListTemplates(cancellationToken)).Unwrap().ToList();

        public async Task<Template> GetTemplate(string templateType, CancellationToken cancellationToken = default)
            => (await api.GetTemplate(templateType, cancellationToken)).Unwrap();
    }
}
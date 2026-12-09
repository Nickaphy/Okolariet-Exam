using Web.Api.Contracts;

namespace Web.Ports.Templates
{
    public interface ITemplateGateway
    {
        Task<IReadOnlyList<Template>> ListTemplates(CancellationToken cancellationToken = default);
        Task<Template> GetTemplate(string templateType, CancellationToken cancellationToken = default);
    }
}
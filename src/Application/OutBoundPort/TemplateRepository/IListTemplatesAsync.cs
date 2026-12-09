using Domain.Entities;

namespace Application.OutBoundPort.TemplateRepository
{
    public interface IListTemplatesAsync
    {
        Task<IReadOnlyList<Template>> ListTemplatesAsync(CancellationToken ct);
    }
}
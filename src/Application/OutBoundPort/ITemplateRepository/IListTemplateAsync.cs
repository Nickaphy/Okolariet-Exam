using Domain.Entities;

namespace Application.OutBoundPort.ITemplateRepository
{
    public interface IListTemplatesAsync
    {
        Task<IReadOnlyList<Template>> ListTemplatesAsync(CancellationToken ct);
    }
}
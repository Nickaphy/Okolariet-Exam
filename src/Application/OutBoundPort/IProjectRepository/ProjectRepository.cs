using Application.Helpers;
using Domain.Entities;

namespace Application.OutBoundPort.IProjectRepository
{
    // Outbound ports: what use cases need from the outside world (database etc.).
    // Application defines the interfaces and Infrastructure implements them; one interface per action.

    public interface IAddProjectAsync { Task AddAsync(Project project, CancellationToken ct); }

    public interface IGetProjectByIdAsync { Task<Project?> GetByIdAsync(Guid id, CancellationToken ct); }

    public interface IListProjectsAsync { Task<PagedList<Project>> ListAsync(int page, int pageSize, CancellationToken ct); }

    public interface IUpdateProjectAsync { Task UpdateAsync(Project project, CancellationToken ct); }

    // Related pages and versions are deleted too (cascade, in Infrastructure).
    public interface IDeleteProjectAsync { Task DeleteAsync(Project project, CancellationToken ct); }

    // Whether a page belongs to a given project (used for the start-page rule).
    public interface IModdedTemplateBelongsToProjectAsync
    {
        Task<bool> BelongsToProjectAsync(Guid moddedTemplateId, Guid projectId, CancellationToken ct);
    }
}
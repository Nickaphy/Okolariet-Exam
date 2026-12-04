using Web.Api.Contracts;
using Web.Ports.Helpers;

namespace Web.Ports.Projects
{
    // Contract between the Blazor pages and the API for projects: pages know only this interface, nothing about HTTP or Refit.
    // Mirrors IProjectsApi in Generated/Output.cs, minus IApiResponse, with IReadOnlyList/PagedResult instead of ICollection.
    public interface IProjectGateway
    {
        // One page of the project list (default page 1, 20 per page). PagedResult has HasNext/HasPrevious for the paging buttons.
        Task<PagedResult<Project>> ListProjects(int page = 1, int pageSize = 20, CancellationToken ct = default);

        Task<Project> CreateProject(ProjectInput body, CancellationToken ct = default);

        Task<Project> GetProject(Guid projectId, CancellationToken ct = default);

        // Also returns the project's ETag (see Versioned), which UpdateProject needs.
        Task<Versioned<Project>> GetProjectWithETag(Guid projectId, CancellationToken ct = default);

        // ifMatch is the project's ETag from the last fetch; the API refuses the save if someone else changed it meanwhile.
        Task<Project> UpdateProject(Guid projectId, ProjectInput body, string ifMatch, CancellationToken ct = default);

        Task DeleteProject(Guid projectId, CancellationToken ct = default);
    }
}
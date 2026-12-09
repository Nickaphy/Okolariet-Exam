using Web.Api;
using Web.Api.Contracts;
using Web.Helpers;
using Web.Ports.Helpers;
using Web.Ports.Projects;

namespace Web.Adapters.Projects
{
    // Calls the API through IProjectsApi (Refit). Unwrap() returns the data or throws GatewayException with the status;
    // EnsureSuccess() is for responses without content (e.g. delete).
    public class ProjectGateway(IProjectsApi api) : IProjectGateway
    {
        public async Task<PagedResult<Project>> ListProjects(int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            var p = (await api.ListProjects(page, pageSize, ct)).Unwrap();

            // Repack the API's ProjectPage into our own PagedResult.
            return new PagedResult<Project>(p.Items.ToList(), p.Page, p.PageSize, p.TotalCount);
        }

        public async Task<Project> CreateProject(ProjectInput body, CancellationToken ct = default)
            => (await api.CreateProject(body, ct)).Unwrap();

        public async Task<Project> GetProject(Guid projectId, CancellationToken ct = default)
            => (await api.GetProject(projectId, ct)).Unwrap();

        // The ETag is in the response headers, so it is read out here.
        public async Task<Versioned<Project>> GetProjectWithETag(Guid projectId, CancellationToken ct = default)
        {
            var response = await api.GetProject(projectId, ct);
            return new Versioned<Project>(response.Unwrap(), response.Headers?.ETag?.Tag);
        }

        public async Task<Project> UpdateProject(Guid projectId, ProjectInput body, string ifMatch, CancellationToken ct = default)
            => (await api.UpdateProject(projectId, body, ifMatch, ct)).Unwrap();

        public async Task DeleteProject(Guid projectId, CancellationToken ct = default)
            => (await api.DeleteProject(projectId, ct)).EnsureSuccess();
    }
}
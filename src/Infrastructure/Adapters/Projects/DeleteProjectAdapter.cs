using Application.OutBoundPort.IProjectRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Projects
{
    public sealed class DeleteProjectAdapter(OkolarietDbContext db) : IDeleteProjectAsync
    {
        // Cascades to the project's pages, questions, versions, sessions and results. Assets are shared and left alone.
        public async Task DeleteAsync(Project project, CancellationToken ct)
        {
            db.Projects.Remove(project);
            await db.SaveChangesAsync(ct);
        }
    }
}

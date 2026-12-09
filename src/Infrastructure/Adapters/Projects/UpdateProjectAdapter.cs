using Application.OutBoundPort.ProjectRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Projects
{
    public sealed class UpdateProjectAdapter(OkolarietDbContext db) : IUpdateProjectAsync
    {
        public async Task UpdateAsync(Project project, CancellationToken ct)
        {
            // No db.Update(): the entity is tracked (GetProjectByIdAdapter), so change detection saves exactly what changed.
            await db.SaveChangesAsync(ct);
        }
    }
}

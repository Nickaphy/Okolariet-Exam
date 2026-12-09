using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Versions
{
    public sealed class GetVersionAdapter(OkolarietDbContext db) : IGetVersionAsync
    {
        public Task<PublishedVersion?> GetVersionAsync(Guid projectId, int versionNumber, CancellationToken ct) =>
            db.PublishedVersions
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.ProjectId == projectId && v.VersionNumber == versionNumber, ct);
    }
}

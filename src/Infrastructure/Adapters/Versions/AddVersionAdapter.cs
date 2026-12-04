using Application.OutBoundPort.IVersionRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Versions
{
    public sealed class AddVersionAdapter(OkolarietDbContext db) : IAddVersionAsync
    {
        // A simultaneous publish fails on the unique index (ProjectId, VersionNumber) instead of creating a duplicate number.
        public async Task AddAsync(PublishedVersion version, CancellationToken ct)
        {
            db.PublishedVersions.Add(version);
            await db.SaveChangesAsync(ct);
        }
    }
}

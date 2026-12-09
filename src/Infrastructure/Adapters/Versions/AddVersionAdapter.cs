using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Versions
{
    public sealed class AddVersionAdapter(OkolarietDbContext db) : IAddVersionAsync
    {
        // The project is the tracked instance from GetProjectByIdAdapter, so this one SaveChanges writes the new version and the
        // project's LatestVersionNumber in one transaction: both are saved, or neither is.
        // A simultaneous publish fails on the unique index (ProjectId, VersionNumber) or on the project's RowVersion; both become 409.
        public async Task AddAsync(PublishedVersion version, Project project, CancellationToken ct)
        {
            if (db.Entry(project).State == EntityState.Detached)
                throw new InvalidOperationException("Load the project through IGetProjectByIdAsync before publishing it.");

            db.PublishedVersions.Add(version);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConcurrencyException("Someone else published at the same time. Reload and try again.");
            }
        }
    }
}

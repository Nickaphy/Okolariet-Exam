using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace xUnitTests.ApplicationTests.Fakes
{
    public class FakeVersionRepository :
        IAddVersionAsync, IListVersionsAsync, IGetLatestVersionAsync, IGetVersionAsync, IBuildSnapshotAsync
    {
        public List<PublishedVersion> Versions { get; } = new();

        // What BuildAsync returns. Set it to a failed Result to simulate a project that can't be published yet.
        public Result<BuiltSnapshot> SnapshotResult { get; set; } = Result.Ok(Built(EmptySnapshot()));

        public bool FailOnSave { get; set; }   // simulates the database being unavailable

        public static VersionSnapshot EmptySnapshot() => new(Appearance.Empty, Guid.NewGuid(), []);

        public static BuiltSnapshot Built(VersionSnapshot snapshot) => new(snapshot, new Dictionary<Guid, Guid>());

        // The real adapter saves the version and the project in one SaveChanges; here both are just kept in memory.
        public Task AddAsync(PublishedVersion version, Project project, CancellationToken ct)
        {
            if (FailOnSave)
                throw new InvalidOperationException("Database unavailable.");
            Versions.Add(version);
            return Task.CompletedTask;
        }

        // Newest first, like the real adapter.
        public Task<IReadOnlyList<PublishedVersion>> ListAsync(Guid projectId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PublishedVersion>>(
                Versions.Where(v => v.ProjectId == projectId).OrderByDescending(v => v.VersionNumber).ToList());

        public Task<PublishedVersion?> GetLatestAsync(Guid projectId, CancellationToken ct)
            => Task.FromResult(Versions.Where(v => v.ProjectId == projectId).OrderByDescending(v => v.VersionNumber).FirstOrDefault());

        public Task<PublishedVersion?> GetVersionAsync(Guid projectId, int versionNumber, CancellationToken ct)
            => Task.FromResult(Versions.FirstOrDefault(v => v.ProjectId == projectId && v.VersionNumber == versionNumber));

        public Task<Result<BuiltSnapshot>> BuildAsync(Guid projectId, CancellationToken ct)
            => Task.FromResult(SnapshotResult);
    }
}

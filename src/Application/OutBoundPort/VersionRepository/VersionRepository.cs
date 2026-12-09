using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace Application.OutBoundPort.VersionRepository
{
    // Outbound ports for versions.

    // Saves the new version together with the project's new LatestVersionNumber in one save (one transaction).
    // The project must be the tracked instance from IGetProjectByIdAsync. A simultaneous publish throws ConcurrencyException.
    public interface IAddVersionAsync { Task AddAsync(PublishedVersion version, Project project, CancellationToken ct); }

    public interface IListVersionsAsync { Task<IReadOnlyList<PublishedVersion>> ListAsync(Guid projectId, CancellationToken ct); }

    public interface IGetLatestVersionAsync { Task<PublishedVersion?> GetLatestAsync(Guid projectId, CancellationToken ct); }

    // One specific published version; null if it doesn't exist.
    public interface IGetVersionAsync { Task<PublishedVersion?> GetVersionAsync(Guid projectId, int versionNumber, CancellationToken ct); }

    // Builds a snapshot of the current content (without which answers are correct) plus the correct answers, kept apart.
    // Returns a 422 BusinessRuleError if the project can't be published, e.g. no start page
    // or a quiz question without exactly one correct answer.
    public interface IBuildSnapshotAsync { Task<Result<BuiltSnapshot>> BuildAsync(Guid projectId, CancellationToken ct); }
}
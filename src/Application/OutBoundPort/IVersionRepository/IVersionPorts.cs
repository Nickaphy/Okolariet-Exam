using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace Application.OutBoundPort.IVersionRepository
{
    // Outbound ports for versions.

    public interface IAddVersionAsync { Task AddAsync(PublishedVersion version, CancellationToken ct); }

    public interface IListVersionsAsync { Task<IReadOnlyList<PublishedVersion>> ListAsync(Guid projectId, CancellationToken ct); }

    public interface IGetLatestVersionAsync { Task<PublishedVersion?> GetLatestAsync(Guid projectId, CancellationToken ct); }

    // Builds a snapshot of the current content (without which answers are correct).
    // Returns a 422 BusinessRuleError if the project can't be published, e.g. no start page
    // or a quiz question without exactly one correct answer.
    public interface IBuildSnapshotAsync { Task<Result<VersionSnapshot>> BuildAsync(Guid projectId, CancellationToken ct); }
}
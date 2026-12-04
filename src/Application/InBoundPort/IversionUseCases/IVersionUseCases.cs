using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace Application.InBoundPort.IVersionUseCases
{
    // Inbound ports for version history; one method per endpoint.

    public interface IListVersionsUseCase { Task<Result<IReadOnlyList<PublishedVersion>>> ListAsync(Guid projectId, CancellationToken ct); }

    public interface IPublishVersionUseCase { Task<Result<PublishedVersion>> PublishAsync(Guid projectId, CancellationToken ct); }

    public interface IGetLatestVersionUseCase { Task<Result<PublishedVersion>> GetLatestAsync(Guid projectId, CancellationToken ct); }

    // Returns a VersionSnapshot, not a PublishedVersion: a preview is never stored, so it has no real version number.
    public interface IGetDraftVersionUseCase { Task<Result<VersionSnapshot>> GetDraftAsync(Guid projectId, CancellationToken ct); }
}
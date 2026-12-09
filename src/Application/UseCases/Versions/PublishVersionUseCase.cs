using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.ErrorMessages;
using Application.InBoundPort.VersionUseCases;
using Application.OutBoundPort.ProjectRepository;
using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;

namespace Application.UseCases.Versions
{
    // Publishes a project: builds a snapshot, gives it the next version number and stores it.
    public class PublishVersionUseCase(
        IGetProjectByIdAsync getProject,
        IBuildSnapshotAsync buildSnapshot,
        IGetLatestVersionAsync getLatest,
        IAddVersionAsync add,
        TimeProvider time,
        ILogger<PublishVersionUseCase>? logger = null) : IPublishVersionUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<PublishVersionUseCase>.Instance;

        public async Task<Result<PublishedVersion>> PublishAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                var project = await getProject.GetByIdAsync(projectId, ct);
                if (project is null) return Result.Fail<PublishedVersion>(new NotFoundError("Project not found."));

                var built = await buildSnapshot.BuildAsync(projectId, ct);
                if (built.IsFailed) return built.ToResult<PublishedVersion>();

                // Next number = latest + 1; 1 if never published.
                var latest = await getLatest.GetLatestAsync(projectId, ct);
                var next = (latest?.VersionNumber ?? 0) + 1;

                var version = PublishedVersion.Create(projectId, next, time.GetUtcNow(), built.Value.Snapshot, built.Value.CorrectAnswers);
                project.RegisterPublishedVersion(next);

                // One save: the version and the project's LatestVersionNumber are stored together or not at all.
                await add.AddAsync(version, project, ct);

                return Result.Ok(version);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(PublishVersionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
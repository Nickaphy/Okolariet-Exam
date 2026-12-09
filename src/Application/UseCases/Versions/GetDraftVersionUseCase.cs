using Application.ErrorMessages;
using Application.InBoundPort.VersionUseCases;
using Application.OutBoundPort.ProjectRepository;
using Application.OutBoundPort.VersionRepository;
using Domain.ValueObjects;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Versions
{
    // Preview: builds a snapshot of the current content without saving it.
    public class GetDraftVersionUseCase(IGetProjectByIdAsync getProject, IBuildSnapshotAsync build, ILogger<GetDraftVersionUseCase>? logger = null) : IGetDraftVersionUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetDraftVersionUseCase>.Instance;

        public async Task<Result<VersionSnapshot>> GetDraftAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                if (await getProject.GetByIdAsync(projectId, ct) is null)
                    return Result.Fail<VersionSnapshot>(new NotFoundError("Project not found."));

                // Returns the snapshot, or 422 if the project isn't ready; nothing is saved.
                var built = await build.BuildAsync(projectId, ct);
                if (built.IsFailed)
                    return built.ToResult<VersionSnapshot>();
                return Result.Ok(built.Value.Snapshot);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetDraftVersionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
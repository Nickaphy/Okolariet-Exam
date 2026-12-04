using Application.ErrorMessages;
using Application.InBoundPort.IVersionUseCases;
using Application.OutBoundPort.IProjectRepository;
using Application.OutBoundPort.IVersionRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Versions
{
    public class ListVersionsUseCase(IGetProjectByIdAsync getProject, IListVersionsAsync list, ILogger<ListVersionsUseCase>? logger = null) : IListVersionsUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<ListVersionsUseCase>.Instance;

        public async Task<Result<IReadOnlyList<PublishedVersion>>> ListAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                // Check the project first, so an unknown project is 404 rather than an empty list.
                if (await getProject.GetByIdAsync(projectId, ct) is null)
                    return Result.Fail<IReadOnlyList<PublishedVersion>>(new NotFoundError("Project not found."));

                return Result.Ok(await list.ListAsync(projectId, ct));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListVersionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
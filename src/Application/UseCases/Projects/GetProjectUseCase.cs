using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IProjectUseCases;
using Application.OutBoundPort.IProjectRepository;
using Domain.Entities;
using FluentResults;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Projects
{
    public class GetProjectUseCase(IGetProjectByIdAsync getById, ILogger<GetProjectUseCase>? logger = null) : IGetProjectUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetProjectUseCase>.Instance;

        public async Task<Result<Project>> GetAsync(Guid id, CancellationToken ct)
        {
            try
            {
                var project = await getById.GetByIdAsync(id, ct);
                return project is null
                    ? Result.Fail<Project>(new NotFoundError("Project not found."))
                    : Result.Ok(project);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
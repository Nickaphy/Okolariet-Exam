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
    public class ListProjectsUseCase(IListProjectsAsync list, ILogger<ListProjectsUseCase>? logger = null) : IListProjectsUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<ListProjectsUseCase>.Instance;

        public async Task<Result<PagedList<Project>>> ListAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                return Result.Ok(await list.ListAsync(page, pageSize, ct));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListProjectsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
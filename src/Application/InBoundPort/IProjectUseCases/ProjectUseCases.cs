using Application.Commands.ProjectCommands;
using Application.Helpers;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IProjectUseCases
{
    // Inbound ports: what controllers can ask Application to do, one method per endpoint.
    // Result<T> holds a value or an expected error (e.g. "not found").

    public interface IListProjectsUseCase { Task<Result<PagedList<Project>>> ListAsync(int page, int pageSize, CancellationToken ct); }

    public interface IGetProjectUseCase { Task<Result<Project>> GetAsync(Guid id, CancellationToken ct); }

    public interface ICreateProjectUseCase { Task<Result<Project>> CreateAsync(CreateProjectCommand command, CancellationToken ct); }

    public interface IUpdateProjectUseCase { Task<Result<Project>> UpdateAsync(UpdateProjectCommand command, CancellationToken ct); }

    public interface IDeleteProjectUseCase { Task<Result> DeleteAsync(DeleteProjectCommand command, CancellationToken ct); }
}
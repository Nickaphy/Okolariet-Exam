using FluentResults;

namespace Application.InBoundPort.UserUseCases
{
    public interface IDeleteUserUseCase
    {
        Task<Result> DeleteAsync(Guid userId, CancellationToken ct);
    }
}
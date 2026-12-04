using FluentResults;

namespace Application.InBoundPort.IUserUsecases
{
    public interface IDeleteUserUseCase
    {
        Task<Result> DeleteAsync(Guid userId, CancellationToken ct);
    }
}
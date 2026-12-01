using FluentResults;

namespace Application.InBoundPort.IUserUsecases
{
    // Inbound port to delete a leaderboard entry (user)
    public interface IDeleteUserUseCase
    {
        Task<Result> DeleteAsync(Guid userId, CancellationToken ct);
    }
}
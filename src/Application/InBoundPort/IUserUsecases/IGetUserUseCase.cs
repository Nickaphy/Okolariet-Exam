using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IUserUsecases
{
    public interface IGetUserUseCase
    {
        Task<Result<User>> GetAsync(Guid userId, CancellationToken ct);
    }
}
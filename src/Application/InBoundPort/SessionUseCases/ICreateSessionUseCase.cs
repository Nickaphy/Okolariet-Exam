using Application.Commands.SessionCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.SessionUseCases
{
    public interface ICreateSessionUseCase
    {
        Task<Result<Session>> CreateAsync(CreateSessionCommand command, CancellationToken ct);
    }
}

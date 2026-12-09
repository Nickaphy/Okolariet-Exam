using Application.Commands.NicknameCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.NicknameUseCases
{
    public interface IAddWordUseCase
    {
        Task<Result<NicknameWord>> AddWordAsync(AddNicknameWordCommand command, CancellationToken ct);
    }
}

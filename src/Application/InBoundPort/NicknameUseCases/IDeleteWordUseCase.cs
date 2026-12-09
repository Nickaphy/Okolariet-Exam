using Application.Commands.NicknameCommands;
using FluentResults;

namespace Application.InBoundPort.NicknameUseCases
{
    public interface IDeleteWordUseCase
    {
        Task<Result> DeleteWordAsync(DeleteNicknameWordCommand command, CancellationToken ct);
    }
}

using Application.Commands.ModdedTemplateCommands;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface IClearItemUseCase
    {
        Task<Result> ClearItemAsync(ClearItemCommand command, CancellationToken ct);
    }
}
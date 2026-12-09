using Application.Commands.ModdedTemplateCommands;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface IClearItemUseCase
    {
        Task<Result> ClearItemAsync(ClearItemCommand command, CancellationToken ct);
    }
}
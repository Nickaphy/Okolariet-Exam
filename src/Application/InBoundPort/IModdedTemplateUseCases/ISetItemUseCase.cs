using Application.Commands.ModdedTemplateCommands;
using Application.Helpers;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface ISetItemUseCase
    {
        Task<Result<SetItemResult>> SetItemAsync(SetItemCommand command, CancellationToken ct);
    }
}
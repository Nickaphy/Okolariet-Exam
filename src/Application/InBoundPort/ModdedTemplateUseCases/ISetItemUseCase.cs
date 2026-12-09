using Application.Commands.ModdedTemplateCommands;
using Application.Helpers;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface ISetItemUseCase
    {
        Task<Result<SetItemResult>> SetItemAsync(SetItemCommand command, CancellationToken ct);
    }
}
using Application.Commands.ModdedTemplateCommands;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface IDeleteModdedTemplateUseCase
    {
        Task<Result> DeleteAsync(DeleteModdedTemplateCommand command, CancellationToken ct);
    }
}
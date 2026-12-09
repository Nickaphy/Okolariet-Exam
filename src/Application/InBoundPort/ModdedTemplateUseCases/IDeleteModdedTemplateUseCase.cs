using Application.Commands.ModdedTemplateCommands;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface IDeleteModdedTemplateUseCase
    {
        Task<Result> DeleteAsync(DeleteModdedTemplateCommand command, CancellationToken ct);
    }
}
using Application.Commands.ModdedTemplateCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface IUpdateModdedTemplateUseCase
    {
        Task<Result<ModdedTemplate>> UpdateAsync(UpdateModdedTemplateCommand command, CancellationToken ct);
    }
}
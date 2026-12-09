using Application.Commands.ModdedTemplateCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface IUpdateModdedTemplateUseCase
    {
        Task<Result<ModdedTemplate>> UpdateAsync(UpdateModdedTemplateCommand command, CancellationToken ct);
    }
}
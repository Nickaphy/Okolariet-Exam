using Application.Commands.ModdedTemplateCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface ICreateModdedTemplateUseCase
    {
        Task<Result<ModdedTemplate>> CreateAsync(CreateModdedTemplateCommand command, CancellationToken ct);
    }
}
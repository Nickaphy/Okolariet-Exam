using Application.Commands.ModdedTemplateCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface ICreateModdedTemplateUseCase
    {
        Task<Result<ModdedTemplate>> CreateAsync(CreateModdedTemplateCommand command, CancellationToken ct);
    }
}
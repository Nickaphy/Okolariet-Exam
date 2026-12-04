using Application.Helpers;
using FluentResults;

namespace Application.InBoundPort.IModdedTemplateUseCases
{
    public interface IGetModdedTemplateUseCase
    {
        Task<Result<ModdedTemplateWithQuestions>> GetAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}
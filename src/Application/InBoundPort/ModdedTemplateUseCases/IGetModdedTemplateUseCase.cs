using Application.Helpers;
using FluentResults;

namespace Application.InBoundPort.ModdedTemplateUseCases
{
    public interface IGetModdedTemplateUseCase
    {
        Task<Result<ModdedTemplateWithQuestions>> GetAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.TemplateUseCases
{
    public interface IGetTemplateUseCase
    {
        Task<Result<Template>> GetAsync(string templateType, CancellationToken ct);
    }
}
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.ITemplateUseCases
{
    public interface IGetTemplateUseCase
    {
        Task<Result<Template>> GetAsync(string templateType, CancellationToken ct);
    }
}
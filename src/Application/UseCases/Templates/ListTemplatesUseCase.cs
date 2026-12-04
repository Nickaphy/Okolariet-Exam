using Application.InBoundPort.ITemplateUseCases;   
using Application.OutBoundPort.ITemplateRepository; 
using Domain.Entities;                              
using FluentResults;                                 
using Application.ErrorMessages;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Templates
{
    public class ListTemplatesUseCase(IListTemplatesAsync listTemplates, ILogger<ListTemplatesUseCase>? logger = null) : IListTemplatesUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<ListTemplatesUseCase>.Instance;

        public async Task<Result<IReadOnlyList<Template>>> ListAsync(CancellationToken ct)
        {
            try
            {
                var templates = await listTemplates.ListTemplatesAsync(ct);
                return Result.Ok(templates);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListTemplatesUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
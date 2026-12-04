using Application.ErrorMessages;                  
using Application.InBoundPort.ITemplateUseCases;   
using Application.OutBoundPort.ITemplateRepository;  
using Domain.Entities;                             
using FluentResults;                                
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Templates
{
    public class GetTemplateUseCase(IGetTemplateByTypeAsync getTemplate, ILogger<GetTemplateUseCase>? logger = null) : IGetTemplateUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetTemplateUseCase>.Instance;

        public async Task<Result<Template>> GetAsync(string templateType, CancellationToken ct)
        {
            try
            {
                var template = await getTemplate.GetTemplateByTypeAsync(templateType, ct);
                if (template is null)
                    return Result.Fail(new NotFoundError($"Template '{templateType}' not found."));

                return Result.Ok(template);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
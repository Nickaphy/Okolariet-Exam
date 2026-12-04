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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetTemplateUseCase>.Instance;

        public async Task<Result<Template>> GetAsync(string templateType, CancellationToken ct)
        {
            try
            {
                var template = await getTemplate.GetTemplateByTypeAsync(templateType, ct);
                if (template is null)
                    return Result.Fail(new NotFoundError($"Template '{templateType}' not found."));   // 404

                return Result.Ok(template);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListTemplatesUseCase>.Instance;

        public async Task<Result<IReadOnlyList<Template>>> ListAsync(CancellationToken ct)
        {
            try
            {
                var templates = await listTemplates.ListTemplatesAsync(ct);
                return Result.Ok(templates);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListTemplatesUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
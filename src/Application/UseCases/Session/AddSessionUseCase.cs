using Application.Commands.Sessions;           
using Application.ErrorMessages;                 
using Application.InBoundPort;                    
using Application.OutBoundPort.IProjectRepository; 
using Application.OutBoundPort.ISessionRepository;   
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Sessions
{
    // Starts a guest's session in the kiosk (POST /sessions). The session is what a guest's quiz answers are saved against.
    public class AddSessionUseCase(IProjectExistsAsync projectExists, ICreateSessionAsync createSession, ILogger<AddSessionUseCase>? logger = null) : IPostSessionAsync
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<AddSessionUseCase>.Instance;

        public async Task<Result<Session>> PostSessionAsync(CreateSessionCommand command, CancellationToken ct)
        {
            try
            {
                if (!await projectExists.ProjectExistsAsync(command.ProjectId, ct))
                    return Result.Fail<Session>(new NotFoundError($"The project for projectId '{command.ProjectId}' does not exist."));

                var session = Session.Create(command.ProjectId);
                await createSession.CreateSessionAsync(session, ct);
                return Result.Ok(session);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(AddSessionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

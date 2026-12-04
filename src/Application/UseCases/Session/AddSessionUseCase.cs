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
    // Starts a guest's session in the kiosk. Quiz answers are saved against it.
    public class AddSessionUseCase(IProjectExistsAsync projectExists, ICreateSessionAsync createSession, ILogger<AddSessionUseCase>? logger = null) : IPostSessionAsync
    {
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
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(AddSessionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

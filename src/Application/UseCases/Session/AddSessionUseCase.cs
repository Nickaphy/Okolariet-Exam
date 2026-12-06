using Application.Commands.Sessions;                 // CreateSessionCommand
using Application.ErrorMessages;                     // NotFoundError
using Application.InBoundPort;                       // IPostSessionAsync
using Application.OutBoundPort.IProjectRepository;   // IProjectExistsAsync
using Application.OutBoundPort.ISessionRepository;   // ICreateSessionAsync
using Domain.Entities;
using FluentResults;

namespace Application.UseCases.Sessions
{
    // Starts a guest's session in the kiosk (POST /sessions). The session is what a guest's quiz answers are saved against.
    public class AddSessionUseCase(IProjectExistsAsync projectExists, ICreateSessionAsync createSession) : IPostSessionAsync
    {
        public async Task<Result<Session>> PostSessionAsync(CreateSessionCommand command, CancellationToken ct)
        {
            if (!await projectExists.ProjectExistsAsync(command.ProjectId, ct))
                return Result.Fail<Session>(new NotFoundError($"The project for projectId '{command.ProjectId}' does not exist."));

            var session = Session.Create(command.ProjectId);
            await createSession.CreateSessionAsync(session, ct);
            return Result.Ok(session);
        }
    }
}

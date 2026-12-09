using Application.Commands.SessionCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.SessionUseCases;
using Application.OutBoundPort.ProjectRepository;
using Application.OutBoundPort.SessionRepository;
using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using Domain.Exceptions;
using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Sessions
{
    // Starts a guest's session in the kiosk. The session remembers which published version the guest plays,
    // so answers are scored against that version even if staff publish a new one meanwhile.
    public class CreateSessionUseCase(
        IProjectExistsAsync projectExists,
        IGetLatestVersionAsync getLatestVersion,
        IGetVersionAsync getVersion,
        ICreateSessionAsync createSession,
        TimeProvider time,
        ILogger<CreateSessionUseCase>? logger = null) : ICreateSessionUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<CreateSessionUseCase>.Instance;

        public async Task<Result<Session>> CreateAsync(CreateSessionCommand command, CancellationToken ct)
        {
            try
            {
                if (!await projectExists.ProjectExistsAsync(command.ProjectId, ct))
                    return Result.Fail<Session>(new NotFoundError($"The project for projectId '{command.ProjectId}' does not exist."));

                var version = command.VersionNumber is int number
                    ? await getVersion.GetVersionAsync(command.ProjectId, number, ct)
                    : await getLatestVersion.GetLatestAsync(command.ProjectId, ct);

                if (version is null)
                    return Result.Fail<Session>(new BusinessRuleError(command.VersionNumber is null
                        ? "The project has not been published yet."
                        : $"Version {command.VersionNumber} of the project does not exist."));

                var session = Session.Create(command.ProjectId, version.VersionNumber, time.GetUtcNow());
                await createSession.CreateSessionAsync(session, ct);
                return Result.Ok(session);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateSessionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

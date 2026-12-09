using Application.Commands.AuthCommands;
using Application.InBoundPort.AuthUseCases;
using Application.OutBoundPort.AuthRepository.Logins;
using FluentResults;
using Application.ErrorMessages;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Auth
{
    public sealed class LogoutUseCase : ILogoutUseCase // Logs the user out and revokes their token.
    {
        private readonly IGetLoginByIdAsync getLoginById;
        private readonly IUpdateLoginAsync updateLogin;
        private readonly TimeProvider time;
        private readonly ILogger log;

        public LogoutUseCase(IGetLoginByIdAsync getLoginById, IUpdateLoginAsync updateLogin, TimeProvider time, ILogger<LogoutUseCase>? logger = null)
        {
            log = logger ?? NullLogger<LogoutUseCase>.Instance;
            this.getLoginById = getLoginById;
            this.updateLogin = updateLogin;
            this.time = time;
        }
        public async Task<Result> ExecuteAsync(LogoutCommand command, CancellationToken ct = default)
        {
            try
            {
                var login = await getLoginById.GetLoginByIdAsync(command.LoginId, ct);
                if (login is not null && login.RevokedAt is null)
                {
                    login.RevokedAt = time.GetUtcNow();
                    await updateLogin.UpdateLoginAsync(login, ct);
                }
                return Result.Ok();   // Idempotent: logging out twice is fine.
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(LogoutUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

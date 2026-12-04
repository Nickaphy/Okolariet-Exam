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
    public sealed class LogoutUseCase : ILogoutUseCase // Let´'s the user logout and trashes their token
    {
        private readonly IGetLoginByIdAsync getLoginById;
        private readonly IUpdateLoginAsync updateLogin;
        private readonly TimeProvider time;
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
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
                return Result.Ok();   // idempotent: logging out twice is fine
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(LogoutUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

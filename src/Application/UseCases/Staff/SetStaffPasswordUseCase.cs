using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.Commands.StaffCommands;
using Application.ErrorMessages;
using Application.InBoundPort.IStaffUseCases;
using Application.OutBoundPort.AuthRepository.Logins;
using Application.OutBoundPort.IPasswordHash;
using Application.OutBoundPort.IStaffRepository;
using Domain.Services;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;

namespace Application.UseCases.Staff
{
    // Sets a new password. Changing your own needs the current password; an admin resetting someone else's doesn't.
    // Afterwards every login of that staff member is revoked (all devices, also the one that made the change),
    // so a stolen or shared login can't keep refreshing with the old session.
    public class SetStaffPasswordUseCase : ISetStaffPasswordUseCase
    {
        private readonly IGetByIdAsync getById;
        private readonly IUpdateAsync update;
        private readonly IHash hasher;
        private readonly IVerify verifyPassword;
        private readonly IRevokeAllLoginsForStaffAsync revokeAllLogins;
        private readonly TimeProvider time;
        private readonly IPasswordValidatorService _passwordValidator;
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log;
        public SetStaffPasswordUseCase(IGetByIdAsync getById, IUpdateAsync update, IHash hasher, IVerify verifyPassword,
                                       IRevokeAllLoginsForStaffAsync revokeAllLogins, TimeProvider time, ILogger<SetStaffPasswordUseCase>? logger = null)
        {
            log = logger ?? NullLogger<SetStaffPasswordUseCase>.Instance;
            this.getById = getById;
            this.update = update;
            this.hasher = hasher;
            this.verifyPassword = verifyPassword;
            this.revokeAllLogins = revokeAllLogins;
            this.time = time;
            this._passwordValidator = new PasswordValidatorService();
        }
        public async Task<Result> SetPasswordAsync(SetStaffPasswordCommand cmd, CancellationToken ct)
        {
            try
            {
                var member = await getById.GetByIdAsync(cmd.Id, ct);
                if (member is null) 
                    return Result.Fail(new NotFoundError("Staff member not found."));

                var passwordCheck = _passwordValidator.Validate(cmd.NewPassword, member.Email, name: null);
                if (!passwordCheck.IsValid)
                    return Result.Fail(new BusinessRuleError(string.Join(" ", passwordCheck.Errors)));

                var changingOwn = cmd.Id == cmd.RequestedById;
                if (changingOwn && (string.IsNullOrEmpty(cmd.CurrentPassword) || !verifyPassword.Verify(member.PasswordHash, cmd.CurrentPassword)))
                    return Result.Fail(new BusinessRuleError("The current password is missing or wrong."));   // 422

                member.PasswordHash = hasher.Hash(cmd.NewPassword);
                await update.UpdateAsync(member, ct);

                // The spec: all existing logins end. Their access tokens still work for at most 15 minutes (stateless JWT),
                // but they can no longer be refreshed.
                await revokeAllLogins.RevokeAllLoginsForStaffAsync(member.Id, time.GetUtcNow(), ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(SetStaffPasswordUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

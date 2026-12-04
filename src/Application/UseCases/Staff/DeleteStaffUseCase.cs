using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.Commands.StaffCommands;
using Application.ErrorMessages;
using Application.InBoundPort.IStaffUseCases;
using Application.OutBoundPort.IStaffRepository;
using Application.Helpers;
using Domain.Enums;
using Domain.Exceptions;
using FluentResults;

namespace Application.UseCases.Staff
{
    // Delete a Staff member, however the system requires that their is atleast one admin in the system at all times
    public class DeleteStaffUseCase: IDeleteStaffUseCase
    {
        private readonly IGetByIdAsync getById;
        private readonly IDeleteAsync delete;
        private readonly ICountAdminsAsync countAdmins;
        private static readonly SemaphoreSlim _Lock = new(1, 1); // Lock to prevent a double click or race condition from deleting the last admin.
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log;
        public DeleteStaffUseCase(IGetByIdAsync getById, IDeleteAsync delete, ICountAdminsAsync countAdmins, ILogger<DeleteStaffUseCase>? logger = null)
        {
            log = logger ?? NullLogger<DeleteStaffUseCase>.Instance;
            this.getById = getById;
            this.delete = delete;
            this.countAdmins = countAdmins;
        }
        public async Task<Result> DeleteAsync(DeleteStaffCommand cmd, CancellationToken ct)
        {
            await _Lock.WaitAsync();
            try
            {
                if (cmd.Id == cmd.RequestedById)
                    return Result.Fail(new BusinessRuleError("You cannot delete yourself."));   // 422

                var member = await getById.GetByIdAsync(cmd.Id, ct);
                if (member is null) 
                    return Result.Fail(new NotFoundError("Staff member not found.")); // User input error -> we could consider changing to 404, but it feels like a business rule error.

                if (member.Role == StaffRole.Admin && await countAdmins.CountAdminsAsync(ct) <= 1)
                    return Result.Fail(new BusinessRuleError("You cannot delete the last admin."));   // 422

                // The database deletes the member's logins and refresh tokens with them (cascade, see
                // StaffLoginConfiguration), so a deleted member can't refresh. An access token they already
                // have works for at most 15 more minutes.
                await delete.DeleteAsync(member, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
            finally // Ensure we always release lock
            {
                _Lock.Release();
            }
        }
    }
}

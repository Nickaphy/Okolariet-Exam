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
    // Deletes a staff member; there must always be at least one admin.
    public class DeleteStaffUseCase: IDeleteStaffUseCase
    {
        private readonly IGetByIdAsync getById;
        private readonly IDeleteAsync delete;
        private readonly ICountAdminsAsync countAdmins;
        private static readonly SemaphoreSlim _Lock = new(1, 1); // Serialises deletes so a double click can't remove the last admin (single process only).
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
                    return Result.Fail(new BusinessRuleError("You cannot delete yourself."));

                var member = await getById.GetByIdAsync(cmd.Id, ct);
                if (member is null) 
                    return Result.Fail(new NotFoundError("Staff member not found."));

                if (member.Role == StaffRole.Admin && await countAdmins.CountAdminsAsync(ct) <= 1)
                    return Result.Fail(new BusinessRuleError("You cannot delete the last admin."));

                // Logins and refresh tokens go with the member (cascade). An access token already issued works for up to 15 more minutes.
                await delete.DeleteAsync(member, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
            finally
            {
                _Lock.Release();
            }
        }
    }
}

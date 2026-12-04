using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.Commands.StaffCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IStaffUseCases;
using Application.OutBoundPort.IStaffRepository;
using Domain.Entities;
using Domain.Enums;
using FluentResults;
using Domain.Exceptions;

namespace Application.UseCases.Staff
{
    // An admin updates a staff member's e-mail and role; at least one admin must always remain.
    public class UpdateStaffUseCase : IUpdateStaffUseCase
    {
        private readonly IGetByIdAsync getById;
        private readonly IEmailExistsAsync emailExists;
        private readonly ICountAdminsAsync countAdmins;
        private readonly IUpdateAsync update;
        private readonly ILogger log;
        public UpdateStaffUseCase(IGetByIdAsync getById, IEmailExistsAsync emailExists, ICountAdminsAsync countAdmins, IUpdateAsync update, ILogger<UpdateStaffUseCase>? logger = null)
        {
            log = logger ?? NullLogger<UpdateStaffUseCase>.Instance;
            this.getById = getById;
            this.emailExists = emailExists;
            this.countAdmins = countAdmins;
            this.update = update;
        }
        public async Task<Result<StaffMember>> UpdateAsync(UpdateStaffCommand cmd, CancellationToken ct)
        {
            try
            {
                var member = await getById.GetByIdAsync(cmd.Id, ct);
                if (member is null) return Result.Fail(new NotFoundError("Staff member not found."));

                var email = EmailNormalizer.Normalize(cmd.Email);
                if (email != member.Email && await emailExists.EmailExistsAsync(email, member.Id, ct))
                    return Result.Fail(new ConflictError("The e-mail is already in use."));

                if (member.Role == StaffRole.Admin && cmd.Role != StaffRole.Admin
                    && await countAdmins.CountAdminsAsync(ct) <= 1)
                    return Result.Fail(new BusinessRuleError("The system must keep at least one admin."));

                member.Email = email;
                member.Role = cmd.Role;
                await update.UpdateAsync(member, ct);
                return Result.Ok(member);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}

using Application.Commands.StaffCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.StaffUseCases
{
    public interface IUpdateStaffUseCase
    {
        Task<Result<StaffMember>> UpdateAsync(UpdateStaffCommand command, CancellationToken ct);
    }
}

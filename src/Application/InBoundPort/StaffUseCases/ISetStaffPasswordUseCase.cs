using Application.Commands.StaffCommands;
using FluentResults;

namespace Application.InBoundPort.StaffUseCases
{
    public interface ISetStaffPasswordUseCase
    {
        Task<Result> SetPasswordAsync(SetStaffPasswordCommand command, CancellationToken ct);
    }
}

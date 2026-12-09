using Application.Commands.StaffCommands;
using FluentResults;

namespace Application.InBoundPort.StaffUseCases
{
    public interface IDeleteStaffUseCase
    {
        Task<Result> DeleteAsync(DeleteStaffCommand command, CancellationToken ct);
    }
}

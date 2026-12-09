using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.StaffUseCases
{
    public interface IGetStaffUseCase
    {
        Task<Result<StaffMember>> GetAsync(Guid id, CancellationToken ct);
    }
}

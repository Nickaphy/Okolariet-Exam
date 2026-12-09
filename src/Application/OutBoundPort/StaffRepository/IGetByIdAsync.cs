using Domain.Entities;

namespace Application.OutBoundPort.StaffRepository
{
    public interface IGetByIdAsync
    {
        Task<StaffMember?> GetByIdAsync(Guid id, CancellationToken ct);
    }
}

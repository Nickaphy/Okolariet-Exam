using Domain.Entities;

namespace Application.OutBoundPort.StaffRepository
{
    public interface IUpdateAsync
    {
        Task UpdateAsync(StaffMember staff, CancellationToken ct);
    }
}

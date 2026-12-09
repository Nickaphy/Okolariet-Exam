using Domain.Entities;

namespace Application.OutBoundPort.StaffRepository
{
    public interface IAddAsync
    {
        Task AddAsync(StaffMember staff, CancellationToken ct);
    }
}

using Domain.Entities;

namespace Application.OutBoundPort.StaffRepository
{
    public interface IDeleteAsync
    {
        Task DeleteAsync(StaffMember staff, CancellationToken ct);
    }
}

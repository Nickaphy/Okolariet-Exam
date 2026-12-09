using Domain.Entities;

namespace Application.OutBoundPort.StaffRepository
{
    public interface IGetByEmailAsync
    {
        Task<StaffMember?> GetByEmailAsync(string normalizedEmail, CancellationToken ct);
    }
}

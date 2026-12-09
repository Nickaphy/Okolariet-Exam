using Application.OutBoundPort.StaffRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Staff
{
    public sealed class UpdateStaffAdapter(OkolarietDbContext db) : IUpdateAsync
    {
        public async Task UpdateAsync(StaffMember staff, CancellationToken ct)
        {
            // No db.Update(): the entity is tracked (GetStaffByIdAdapter), so change detection saves exactly what changed.
            await db.SaveChangesAsync(ct);
        }
    }
}
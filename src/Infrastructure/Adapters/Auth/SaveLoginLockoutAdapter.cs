using Application.OutBoundPort.AuthRepository.Lockouts;
using Domain.Entities.AuthEntities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.Auth
{
    // Insert or update, depending on whether a row for the e-mail exists.
    public sealed class SaveLoginLockoutAdapter(OkolarietDbContext db) : ISaveLoginLockoutAsync
    {
        public async Task SaveLoginLockoutAsync(LoginLockout lockout, CancellationToken ct = default)
        {
            var existing = await db.LoginLockouts.FindAsync(new object[] { lockout.Email }, ct);
            if (existing is null)
                db.LoginLockouts.Add(lockout);
            else if (!ReferenceEquals(existing, lockout))
                db.Entry(existing).CurrentValues.SetValues(lockout);

            await db.SaveChangesAsync(ct);
        }
    }
}

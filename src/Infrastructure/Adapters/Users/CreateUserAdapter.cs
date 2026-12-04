using Application.OutBoundPort.IUserRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Users
{
    // False (not an exception) when this session already saved a score for this quiz, so the use case can answer 409.
    public sealed class CreateUserAdapter(OkolarietDbContext db) : ICreateUserAsync
    {
        public async Task<bool> CreateUserAsync(User user, CancellationToken ct)
        {
            if (await db.Users.AnyAsync(u => u.SessionId == user.SessionId && u.ModdedTemplateId == user.ModdedTemplateId, ct))
                return false;

            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Two simultaneous saves: the unique index (SessionId, ModdedTemplateId) stopped the second. Detach so the failed insert isn't retried.
                db.Entry(user).State = EntityState.Detached;
                return false;
            }
        }
    }
}

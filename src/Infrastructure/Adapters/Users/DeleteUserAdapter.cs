using Application.OutBoundPort.IUserRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Users;

public sealed class DeleteUserAdapter(OkolarietDbContext db) : IDeleteUserAsync
{
    public async Task<bool> DeleteAsync(Guid userId, CancellationToken ct)
    {
        var deleted = await db.Users
            .Where(user => user.Id == userId)
            .ExecuteDeleteAsync(ct);

        return deleted > 0;
    }
}

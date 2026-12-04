using Application.OutBoundPort.IUserRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Users;

public sealed class GetUserByIdAdapter(OkolarietDbContext db) : IGetUserByIdAsync
{
    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == userId, ct);
}

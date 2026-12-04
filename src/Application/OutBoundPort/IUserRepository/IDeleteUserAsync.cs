namespace Application.OutBoundPort.IUserRepository
{
    public interface IDeleteUserAsync
    {
        // False when no entry with this id exists.
        Task<bool> DeleteAsync(Guid userId, CancellationToken ct);
    }
} 
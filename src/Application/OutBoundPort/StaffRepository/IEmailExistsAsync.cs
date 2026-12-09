namespace Application.OutBoundPort.StaffRepository
{
    public interface IEmailExistsAsync
    {
        Task<bool> EmailExistsAsync(string normalizedEmail, Guid? exceptId, CancellationToken ct);
    }
}

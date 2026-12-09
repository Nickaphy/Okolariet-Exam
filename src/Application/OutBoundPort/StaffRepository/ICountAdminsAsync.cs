namespace Application.OutBoundPort.StaffRepository
{
    public interface ICountAdminsAsync
    {
        Task<int> CountAdminsAsync(CancellationToken ct);
    }
}

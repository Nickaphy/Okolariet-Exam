namespace Application.OutBoundPort.NicknameWordRepository
{
    public interface ICountActiveAsync
    {
        Task<int> CountActiveAsync(CancellationToken ct);
    }
}

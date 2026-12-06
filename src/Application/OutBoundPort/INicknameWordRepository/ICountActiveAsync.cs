namespace Application.OutBoundPort.INicknameWordRepository
{
    public interface ICountActiveAsync
    {
        Task<int> CountActiveAsync(CancellationToken ct);
    }
}

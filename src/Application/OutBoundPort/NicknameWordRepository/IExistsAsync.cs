namespace Application.OutBoundPort.NicknameWordRepository
{
    public interface IExistsAsync
    {
        Task<bool> ExistsAsync(string text, CancellationToken ct);
    }
}

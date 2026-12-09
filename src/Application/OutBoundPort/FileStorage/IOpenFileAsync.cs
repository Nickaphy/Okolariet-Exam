using Domain.Entities;

namespace Application.OutBoundPort.FileStorage
{
    public interface IOpenFileAsync
    {
        Task<Stream?> OpenFileAsync(string storedName, CancellationToken ct);
    }
}
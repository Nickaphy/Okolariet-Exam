using Domain.Entities;

namespace Application.OutBoundPort.FileStorage
{
    public interface IDeleteFileAsync
    {
        Task DeleteFileAsync(string storedName, CancellationToken ct);
    }
}
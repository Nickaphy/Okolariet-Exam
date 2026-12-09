using Domain.Entities;

namespace Application.OutBoundPort.FileStorage
{
    public interface ISaveFileAsync
    {
        Task<string> SaveFileAsync(Stream content, string contentType, CancellationToken ct);   // returns the StoredName
    }
}
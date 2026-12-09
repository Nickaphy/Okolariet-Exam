namespace Application.OutBoundPort.ProjectRepository
{
    public interface IProjectExistsAsync
    {
        Task<bool> ProjectExistsAsync(Guid projectId, CancellationToken ct);
    }
}
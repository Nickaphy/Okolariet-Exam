namespace Application.OutBoundPort.IProjectRepository
{
    public interface IIsMainModdedTemplateAsync
    {
        // True if this is the project's start page (Delete is then blocked with 409).
        Task<bool> IsMainModdedTemplateAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}